using System.Xml;
using System.Xml.Schema;

namespace SepaKit.Validation;

/// <summary>Checks XML against XML schemas (XSD). It is safe to share between threads.</summary>
/// <remarks>
/// The XML is read as a stream and is never loaded completely. DTDs are rejected and external
/// resources are never loaded, so untrusted files can be checked.
/// </remarks>
public sealed class SchemaValidator
{
    private readonly XmlSchemaSet _schemas;

    /// <summary>Creates a validator from one or more XSDs.</summary>
    /// <param name="schemas">
    /// The XSDs, for example one for each version of a message. Each must have its own namespace, which
    /// selects the XSD for a document, and must not depend on other files.
    /// </param>
    /// <exception cref="ArgumentException">There is no XSD.</exception>
    /// <exception cref="XmlException">An XSD is not well-formed XML.</exception>
    /// <exception cref="XmlSchemaException">An XSD is not a valid schema.</exception>
    public SchemaValidator(params Stream[] schemas)
    {
        ArgumentNullException.ThrowIfNull(schemas);
        if (schemas.Length == 0)
        {
            throw new ArgumentException("At least one schema is required.", nameof(schemas));
        }

        _schemas = new XmlSchemaSet { XmlResolver = null };
        foreach (var schema in schemas)
        {
            using var reader = XmlReader.Create(schema, CreateSecureSettings());
            _schemas.Add(null, reader);
        }

        _schemas.Compile();
    }

    /// <summary>Checks a document and reports every violation. The stream is left open.</summary>
    public ValidationResult Validate(Stream xml)
    {
        ArgumentNullException.ThrowIfNull(xml);

        var issues = new List<ValidationIssue>();
        var path = new XPathTracker();

        // The reader reports violations while it moves to a node, when the path still belongs to the
        // previous one. They wait here until the path is up to date.
        var pending = new List<XmlSchemaException>();
        var settings = CreateSecureSettings();
        settings.ValidationType = ValidationType.Schema;
        settings.Schemas = _schemas;
        settings.ValidationEventHandler += (_, e) => pending.Add(e.Exception);

        using var reader = XmlReader.Create(xml, settings);
        try
        {
            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.Element)
                {
                    path.Enter(reader.LocalName);

                    // Without this check a document with an unknown namespace would pass, because the
                    // reader does not validate elements that the schema does not know.
                    if (reader.Depth == 0 && !IsKnownRoot(reader))
                    {
                        issues.Add(UnexpectedRoot(reader, path.Current));
                        return new ValidationResult(issues);
                    }
                }

                AddPending(path.Current);

                if (reader.NodeType == XmlNodeType.EndElement || reader is { NodeType: XmlNodeType.Element, IsEmptyElement: true })
                {
                    path.Leave();
                }
            }
        }
        catch (XmlException exception)
        {
            AddPending(path.Current);
            issues.Add(new ValidationIssue(ValidationSeverity.Error, SchemaIssueCodes.MalformedXml, exception.Message)
            {
                XPath = NullIfEmpty(path.Current),
                LineNumber = NullIfZero(exception.LineNumber),
            });
        }

        return new ValidationResult(issues);

        void AddPending(string xpath)
        {
            issues.AddRange(pending.Select(violation =>
                new ValidationIssue(ValidationSeverity.Error, SchemaIssueCodes.SchemaViolation, violation.Message)
                {
                    XPath = NullIfEmpty(xpath),
                    LineNumber = NullIfZero(violation.LineNumber),
                }));
            pending.Clear();
        }
    }

    private static XmlReaderSettings CreateSecureSettings() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
    };

    private bool IsKnownRoot(XmlReader reader) =>
        _schemas.GlobalElements.Contains(new XmlQualifiedName(reader.LocalName, reader.NamespaceURI));

    private static ValidationIssue UnexpectedRoot(XmlReader reader, string xpath) =>
        new(
            ValidationSeverity.Error,
            SchemaIssueCodes.UnexpectedRoot,
            $"The schema does not define the root element '{reader.LocalName}' in the namespace '{reader.NamespaceURI}'.")
        {
            XPath = xpath,
            LineNumber = NullIfZero(((IXmlLineInfo)reader).LineNumber),
        };

    private static string? NullIfEmpty(string text) => text.Length == 0 ? null : text;

    private static int? NullIfZero(int number) => number == 0 ? null : number;
}
