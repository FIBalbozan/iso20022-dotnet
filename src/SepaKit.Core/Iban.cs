using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace SepaKit;

/// <summary>
/// An International Bank Account Number (ISO 13616) with a known country, the length that country
/// uses and correct check digits.
/// </summary>
/// <remarks>
/// An instance is always valid. White space is removed and letters are converted to upper case,
/// so <c>de89 3704 0044 0532 0130 00</c> and <c>DE89370400440532013000</c> are equal.
/// Country-specific rules for the part after the check digits (the BBAN) are not checked.
/// </remarks>
public sealed record Iban : IParsable<Iban>
{
    private const int HeaderLength = 4;
    private const int PrintGroupLength = 4;

    private Iban(string value) => Value = value;

    /// <summary>The IBAN in electronic format: upper case, without spaces.</summary>
    public string Value { get; }

    /// <summary>The ISO 3166-1 alpha-2 country code, for example <c>DE</c>.</summary>
    public string CountryCode => Value[..2];

    /// <summary>The two check digits.</summary>
    public string CheckDigits => Value[2..HeaderLength];

    /// <summary>The Basic Bank Account Number: everything after the check digits.</summary>
    public string Bban => Value[HeaderLength..];

    /// <summary>Converts a text to an <see cref="Iban"/>.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
    /// <exception cref="FormatException"><paramref name="text"/> is not a valid IBAN.</exception>
    public static Iban Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return TryParse(text, out var iban, out var error)
            ? iban
            : throw new FormatException(Describe(error));
    }

    /// <summary>Converts a text to an <see cref="Iban"/> without throwing.</summary>
    /// <returns><see langword="true"/> if <paramref name="text"/> is a valid IBAN.</returns>
    public static bool TryParse([NotNullWhen(true)] string? text, [NotNullWhen(true)] out Iban? iban) =>
        TryParse(text, out iban, out _);

    /// <summary>Converts a text to an <see cref="Iban"/> without throwing, and reports why it failed.</summary>
    /// <returns><see langword="true"/> if <paramref name="text"/> is a valid IBAN.</returns>
    public static bool TryParse(
        [NotNullWhen(true)] string? text,
        [NotNullWhen(true)] out Iban? iban,
        out IbanError error)
    {
        var normalized = TextNormalizer.RemoveWhiteSpaceAndUpperCase(text);
        error = Check(normalized);
        iban = error == IbanError.None ? new Iban(normalized) : null;
        return iban is not null;
    }

    static Iban IParsable<Iban>.Parse(string s, IFormatProvider? provider) => Parse(s);

    static bool IParsable<Iban>.TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [MaybeNullWhen(false)] out Iban result) => TryParse(s, out result);

    /// <summary>Describes an error for people, without repeating the account number.</summary>
    public static string Describe(IbanError error) => error switch
    {
        IbanError.None => "The IBAN is valid.",
        IbanError.Empty => "The IBAN is empty.",
        IbanError.InvalidStructure =>
            "An IBAN must be a country code and two check digits followed by letters and digits.",
        IbanError.UnknownCountry => "The country code of the IBAN is not in the IBAN registry.",
        IbanError.InvalidLength => "The IBAN does not have the length its country uses.",
        IbanError.InvalidChecksum => "The check digits of the IBAN are wrong.",
        _ => "The IBAN is not valid.",
    };

    /// <summary>Returns the electronic format, for example <c>DE89370400440532013000</c>.</summary>
    public override string ToString() => Value;

    /// <summary>Returns the print format in groups of four, for example <c>DE89 3704 0044 0532 0130 00</c>.</summary>
    public string ToPrintString()
    {
        var builder = new StringBuilder(Value.Length + (Value.Length / PrintGroupLength));
        for (var i = 0; i < Value.Length; i++)
        {
            if (i > 0 && i % PrintGroupLength == 0)
            {
                builder.Append(' ');
            }

            builder.Append(Value[i]);
        }

        return builder.ToString();
    }

    private static IbanError Check(string value)
    {
        if (value.Length == 0)
        {
            return IbanError.Empty;
        }

        if (!HasValidStructure(value))
        {
            return IbanError.InvalidStructure;
        }

        if (!IbanCountryLengths.TryGet(value[..2], out var expectedLength))
        {
            return IbanError.UnknownCountry;
        }

        if (value.Length != expectedLength)
        {
            return IbanError.InvalidLength;
        }

        return HasValidChecksum(value) ? IbanError.None : IbanError.InvalidChecksum;
    }

    private static bool HasValidStructure(string value) =>
        value.Length > HeaderLength
        && char.IsAsciiLetterUpper(value[0])
        && char.IsAsciiLetterUpper(value[1])
        && char.IsAsciiDigit(value[2])
        && char.IsAsciiDigit(value[3])
        && value.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c));

    private static bool HasValidChecksum(string value)
    {
        // Check digits are calculated as 98 - (n mod 97), so they are always in the range 02..98.
        // 00, 01 and 99 can satisfy the modulo test below but are never issued.
        if (value.AsSpan(2, 2) is "00" or "01" or "99")
        {
            return false;
        }

        // ISO 7064 MOD 97-10: move the first four characters to the end, replace letters by
        // numbers (A = 10 ... Z = 35) and divide by 97. The remainder must be 1.
        var remainder = 0;
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[(i + HeaderLength) % value.Length];
            remainder = char.IsAsciiDigit(c)
                ? ((remainder * 10) + (c - '0')) % 97
                : ((remainder * 100) + (c - 'A' + 10)) % 97;
        }

        return remainder == 1;
    }
}
