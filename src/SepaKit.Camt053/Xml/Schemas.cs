using SepaKit.Validation;

namespace SepaKit.Camt053.Xml;

/// <summary>The namespaces and embedded schemas of the supported versions.</summary>
internal static class Schemas
{
    private const string NamespacePrefix = "urn:iso:std:iso:20022:tech:xsd:";

    private static readonly Lazy<SchemaValidator> V02 = new(() => Load(Camt053Version.V02));

    public static bool IsSupported(string xmlNamespace) =>
        Enum.GetValues<Camt053Version>().Any(version => NamespacePrefix + GetMessageName(version) == xmlNamespace);

    public static SchemaValidator GetValidator(Camt053Version version) => version switch
    {
        Camt053Version.V02 => V02.Value,
        _ => throw new ArgumentOutOfRangeException(nameof(version), version, null),
    };

    private static string GetMessageName(Camt053Version version) => version switch
    {
        Camt053Version.V02 => "camt.053.001.02",
        _ => throw new ArgumentOutOfRangeException(nameof(version), version, null),
    };

    private static SchemaValidator Load(Camt053Version version)
    {
        using var stream = typeof(Schemas).Assembly.GetManifestResourceStream(GetMessageName(version) + ".xsd")!;
        return new SchemaValidator(stream);
    }
}
