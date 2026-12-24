using System.Globalization;
using System.Numerics;
using CsCheck;

namespace SepaKit.Tests;

/// <summary>Generates random IBANs with correct check digits.</summary>
internal static class IbanGenerator
{
    private const string Digits = "0123456789";
    private const string Alphabet = Digits + "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    /// <summary>IBANs with letters and digits after the check digits.</summary>
    public static readonly Gen<string> Valid = WithBbanOf(Alphabet);

    /// <summary>IBANs with only digits after the check digits.</summary>
    public static readonly Gen<string> ValidNumeric = WithBbanOf(Digits);

    /// <summary>
    /// Calculates check digits with big integers. This is deliberately not the algorithm of the
    /// library, so that the tests do not repeat its mistakes.
    /// </summary>
    public static string WithCheckDigits(string countryCode, string bban)
    {
        var digits = string.Concat((bban + countryCode + "00").Select(c => Alphabet.IndexOf(c, StringComparison.Ordinal)));
        var checkDigits = 98 - (int)(BigInteger.Parse(digits, CultureInfo.InvariantCulture) % 97);
        return string.Create(CultureInfo.InvariantCulture, $"{countryCode}{checkDigits:00}{bban}");
    }

    private static Gen<string> WithBbanOf(string characters) =>
        from example in Gen.OneOfConst([.. ExampleIbans.All])
        from bban in Gen.Char[characters].Array[example.Length - 4]
        select WithCheckDigits(example[..2], new string(bban));
}
