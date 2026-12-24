using System.Diagnostics.CodeAnalysis;

namespace SepaKit;

/// <summary>An alphabetic currency code (ISO 4217), for example <c>EUR</c>.</summary>
/// <remarks>
/// Only the structure (three letters) is checked, not whether the currency exists. Surrounding
/// white space is removed and letters are converted to upper case.
/// </remarks>
public sealed record CurrencyCode : IParsable<CurrencyCode>
{
    private CurrencyCode(string value) => Value = value;

    /// <summary>The euro, the only currency of SEPA payments.</summary>
    public static CurrencyCode Eur { get; } = new("EUR");

    /// <summary>The code in upper case.</summary>
    public string Value { get; }

    /// <summary>Converts a text to a <see cref="CurrencyCode"/>.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
    /// <exception cref="FormatException"><paramref name="text"/> is not three letters.</exception>
    public static CurrencyCode Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return TryParse(text, out var currency)
            ? currency
            : throw new FormatException("A currency code must be three letters.");
    }

    /// <summary>Converts a text to a <see cref="CurrencyCode"/> without throwing.</summary>
    /// <returns><see langword="true"/> if <paramref name="text"/> is three letters.</returns>
    public static bool TryParse([NotNullWhen(true)] string? text, [NotNullWhen(true)] out CurrencyCode? currency)
    {
        var normalized = text?.Trim().ToUpperInvariant() ?? string.Empty;
        currency = normalized.Length == 3 && normalized.All(char.IsAsciiLetterUpper)
            ? new CurrencyCode(normalized)
            : null;
        return currency is not null;
    }

    static CurrencyCode IParsable<CurrencyCode>.Parse(string s, IFormatProvider? provider) => Parse(s);

    static bool IParsable<CurrencyCode>.TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [MaybeNullWhen(false)] out CurrencyCode result) => TryParse(s, out result);

    /// <summary>Returns <see cref="Value"/>.</summary>
    public override string ToString() => Value;
}
