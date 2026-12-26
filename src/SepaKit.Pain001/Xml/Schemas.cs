using SepaKit.Shared;
using SepaKit.Validation;

namespace SepaKit.Pain001.Xml;

/// <summary>The namespaces and embedded schemas of the supported versions.</summary>
internal static class Schemas
{
    private static readonly Lazy<SchemaValidator> LazyValidator = new(CreateValidator);

    /// <summary>Checks all supported versions. The namespace of the document selects the schema.</summary>
    public static SchemaValidator Validator => LazyValidator.Value;

    public static bool IsSupported(string xmlNamespace) =>
        Enum.GetValues<Pain001Version>().Any(version => GetNamespace(version) == xmlNamespace);

    public static string GetNamespace(Pain001Version version) => MessageNamespace.Prefix + GetMessageName(version);

    private static string GetMessageName(Pain001Version version) => version switch
    {
        Pain001Version.V03 => "pain.001.001.03",
        Pain001Version.V09 => "pain.001.001.09",
        _ => throw new ArgumentOutOfRangeException(nameof(version), version, null),
    };

    private static SchemaValidator CreateValidator()
    {
        var schemas = Enum.GetValues<Pain001Version>()
            .Select(version => typeof(Schemas).Assembly.GetManifestResourceStream(GetMessageName(version) + ".xsd")!)
            .ToArray();
        try
        {
            return new SchemaValidator(schemas);
        }
        finally
        {
            Array.ForEach(schemas, schema => schema.Dispose());
        }
    }
}
