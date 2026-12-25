namespace SepaKit.Validation;

/// <summary>The codes of the issues that <see cref="SchemaValidator"/> reports.</summary>
public static class SchemaIssueCodes
{
    /// <summary>The text is not well-formed XML, or it contains a DTD, which is not allowed.</summary>
    public const string MalformedXml = "XML-001";

    /// <summary>The root element is not defined by the schema, usually because of a different message type or version.</summary>
    public const string UnexpectedRoot = "XSD-001";

    /// <summary>The XML does not follow the schema.</summary>
    public const string SchemaViolation = "XSD-002";
}
