using SepaKit.Shared;
using SepaKit.Validation;

namespace SepaKit.Camt053.Xml;

/// <summary>The namespaces and embedded schemas of the supported versions.</summary>
internal static class Schemas
{
    private static readonly string[] MessageNames = ["camt.053.001.02", "camt.053.001.08"];

    private static readonly Lazy<SchemaValidator> LazyValidator = new(CreateValidator);

    /// <summary>Checks all supported versions. The namespace of the document selects the schema.</summary>
    public static SchemaValidator Validator => LazyValidator.Value;

    public static bool IsSupported(string xmlNamespace) =>
        MessageNames.Any(name => MessageNamespace.Prefix + name == xmlNamespace);

    private static SchemaValidator CreateValidator()
    {
        var schemas = MessageNames
            .Select(name => typeof(Schemas).Assembly.GetManifestResourceStream(name + ".xsd")!)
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
