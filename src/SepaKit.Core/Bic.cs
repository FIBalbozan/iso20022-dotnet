using System.Diagnostics.CodeAnalysis;

namespace SepaKit;

/// <summary>A Business Identifier Code (ISO 9362) with 8 or 11 characters.</summary>
/// <remarks>
/// <para>
/// Only the structure is checked, not whether the code is registered. Surrounding white space is
/// removed and letters are converted to upper case.
/// </para>
/// <para>
/// Equality compares the text. <c>COBADEFF</c> and <c>COBADEFFXXX</c> name the same office but are
/// not equal, so that a message can be read and written without changing it.
/// </para>
/// </remarks>
public sealed record Bic : IParsable<Bic>
{
    private const int LengthWithoutBranch = 8;
    private const int LengthWithBranch = 11;

    private Bic(string value) => Value = value;

    /// <summary>The BIC in upper case.</summary>
    public string Value { get; }

    /// <summary>The four-character code of the institution.</summary>
    public string InstitutionCode => Value[..4];

    /// <summary>The ISO 3166-1 alpha-2 country code.</summary>
    public string CountryCode => Value[4..6];

    /// <summary>The two-character location code.</summary>
    public string LocationCode => Value[6..LengthWithoutBranch];

    /// <summary>The three-character branch code, or null if the BIC has 8 characters.</summary>
    public string? BranchCode => Value.Length == LengthWithBranch ? Value[LengthWithoutBranch..] : null;

    /// <summary>Converts a text to a <see cref="Bic"/>.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
    /// <exception cref="FormatException"><paramref name="text"/> is not a valid BIC.</exception>
    public static Bic Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return TryParse(text, out var bic)
            ? bic
            : throw new FormatException(
                "A BIC must have 8 or 11 letters and digits, with a country code at positions 5 and 6.");
    }

    /// <summary>Converts a text to a <see cref="Bic"/> without throwing.</summary>
    /// <returns><see langword="true"/> if <paramref name="text"/> is a structurally valid BIC.</returns>
    public static bool TryParse([NotNullWhen(true)] string? text, [NotNullWhen(true)] out Bic? bic)
    {
        var normalized = text?.Trim().ToUpperInvariant() ?? string.Empty;
        bic = HasValidStructure(normalized) ? new Bic(normalized) : null;
        return bic is not null;
    }

    static Bic IParsable<Bic>.Parse(string s, IFormatProvider? provider) => Parse(s);

    static bool IParsable<Bic>.TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [MaybeNullWhen(false)] out Bic result) => TryParse(s, out result);

    /// <summary>Returns <see cref="Value"/>.</summary>
    public override string ToString() => Value;

    // The pattern of BICFIDec2014Identifier in the 2019 schemas. The 2009 schemas are stricter
    // (letters only in the first four positions); schema validation covers that difference.
    private static bool HasValidStructure(string value) =>
        value.Length is LengthWithoutBranch or LengthWithBranch
        && char.IsAsciiLetterUpper(value[4])
        && char.IsAsciiLetterUpper(value[5])
        && value.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c));
}
