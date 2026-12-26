using System.Xml.Linq;
using SepaKit.Pain001.Rules;
using SepaKit.Pain001.Xml;
using SepaKit.Shared;
using SepaKit.Validation;

namespace SepaKit.Pain001;

/// <summary>
/// Checks messages against the official schema and the rules for SEPA credit transfers. It is safe to
/// share between threads.
/// </summary>
public sealed class Pain001Validator
{
    private readonly RuleValidator<Pain001Message> _rules;
    private readonly TimeProvider _timeProvider;

    private Pain001Validator(RuleValidator<Pain001Message> rules, TimeProvider timeProvider)
    {
        _rules = rules;
        _timeProvider = timeProvider;
    }

    /// <summary>Creates a validator.</summary>
    /// <param name="configure">Adds your own rules or disables built-in ones. See <see cref="Pain001RuleCodes"/>.</param>
    /// <param name="timeProvider">The clock and time zone for "today", or null for those of the system.</param>
    public static Pain001Validator Create(
        Action<RuleSet<IValidationRule<Pain001Message>>>? configure = null,
        TimeProvider? timeProvider = null)
    {
        var rules = BuiltInRules.Create();
        configure?.Invoke(rules);
        return new Pain001Validator(new RuleValidator<Pain001Message>(rules), timeProvider ?? TimeProvider.System);
    }

    /// <summary>Checks the rules, but not the schema.</summary>
    public ValidationResult Validate(Pain001Message message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return _rules.Validate(message, new ValidationContext { TimeProvider = _timeProvider });
    }

    /// <summary>Checks an XML document against the schema and, if it follows the schema, against the rules.</summary>
    /// <remarks>
    /// The version is detected from the XML namespace. The document is loaded into memory and the stream is left open. Problems in the document never
    /// cause an exception.
    /// </remarks>
    public ValidationResult Validate(Stream xml)
    {
        ArgumentNullException.ThrowIfNull(xml);

        // The document is read twice, but not every stream can be rewound.
        using var buffer = new MemoryStream();
        xml.CopyTo(buffer);

        buffer.Position = 0;
        var schemaResult = Schemas.Validator.Validate(buffer);
        if (!schemaResult.IsValid)
        {
            return schemaResult;
        }

        buffer.Position = 0;
        var root = MessageReader.Load(buffer);
        return ValidateContent(root);
    }

    private ValidationResult ValidateContent(XElement root)
    {
        var visited = new HashSet<XElement>();
        Pain001Message message;
        try
        {
            message = MessageReader.Read(root, visited);
        }
        catch (MessageFormatException exception)
        {
            return new ValidationResult(
            [
                new ValidationIssue(ValidationSeverity.Error, Pain001RuleCodes.UnsupportedContent, exception.Message)
                {
                    XPath = exception.XPath,
                    LineNumber = exception.LineNumber,
                },
            ]);
        }

        var lines = new LineNumberIndex(root, MessageReader.RootPath);
        var context = new ValidationContext { TimeProvider = _timeProvider, FindLineNumber = lines.Find };
        return new ValidationResult(
            _rules.Validate(message, context).Issues.Concat(UnreadElements.Find(root, visited).Select(CreateUnreadIssue)));
    }

    private static ValidationIssue CreateUnreadIssue(XElement element) =>
        new(
            ValidationSeverity.Warning,
            Pain001RuleCodes.UnreadElement,
            $"The element '{element.Name.LocalName}' is not part of the model. Only the schema was checked.")
        {
            XPath = ElementReader.GetXPath(element, MessageReader.RootPath),
            LineNumber = ElementReader.GetLineNumber(element),
        };
}
