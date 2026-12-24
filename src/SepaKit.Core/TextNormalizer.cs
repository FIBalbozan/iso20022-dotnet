namespace SepaKit;

internal static class TextNormalizer
{
    public static string RemoveWhiteSpaceAndUpperCase(string? text) =>
        text is null ? string.Empty : string.Concat(text.Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
}
