using SepaKit.Validation;

namespace SepaKit.Pain001.Xml;

/// <summary>The namespaces and embedded schemas of the supported versions.</summary>
internal static class Schemas
{
    private const string NamespacePrefix = "urn:iso:std:iso:20022:tech:xsd:";

    private static readonly Lazy<SchemaValidator> V03 = new(() => Load(Pain001Version.V03));

    public static string GetNamespace(Pain001Version version) => NamespacePrefix + GetMessageName(version);

    public static SchemaValidator GetValidator(Pain001Version version) => version switch
    {
        Pain001Version.V03 => V03.Value,
        _ => throw new ArgumentOutOfRangeException(nameof(version), version, null),
    };

    private static string GetMessageName(Pain001Version version) => version switch
    {
        Pain001Version.V03 => "pain.001.001.03",
        _ => throw new ArgumentOutOfRangeException(nameof(version), version, null),
    };

    private static SchemaValidator Load(Pain001Version version)
    {
        using var stream = typeof(Schemas).Assembly.GetManifestResourceStream(GetMessageName(version) + ".xsd")!;
        return new SchemaValidator(stream);
    }
}
