using CsCheck;

namespace SepaKit.Tests;

public class IbanPropertyTests
{
    [Fact]
    public void GeneratedIban_IsValid() =>
        IbanGenerator.Valid.Sample(text => Iban.TryParse(text, out _));

    [Fact]
    public void PrintFormat_ParsesToTheSameIban() =>
        IbanGenerator.Valid.Sample(text =>
        {
            var iban = Iban.Parse(text);
            return Iban.Parse(iban.ToPrintString()) == iban
                && Iban.Parse(text.ToLowerInvariant()) == iban;
        });

    [Fact]
    public void ChangingOneDigit_IsDetected() =>
        IbanGenerator.ValidNumeric
            .SelectMany(text => Gen.Select(Gen.Const(text), Gen.Int[2, text.Length - 1], Gen.Int[1, 9]))
            .Sample((text, index, offset) =>
            {
                var chars = text.ToCharArray();
                chars[index] = (char)('0' + ((chars[index] - '0' + offset) % 10));
                return ErrorOf(new string(chars)) == IbanError.InvalidChecksum;
            });

    [Fact]
    public void SwappingAdjacentDigits_IsDetected() =>
        IbanGenerator.ValidNumeric
            .SelectMany(text => Gen.Select(Gen.Const(text), Gen.Int[4, text.Length - 2]))
            .Where((text, index) => text[index] != text[index + 1])
            .Sample((text, index) =>
            {
                var chars = text.ToCharArray();
                (chars[index], chars[index + 1]) = (chars[index + 1], chars[index]);
                return ErrorOf(new string(chars)) == IbanError.InvalidChecksum;
            });

    [Fact]
    public void CheckDigitsOutsideIssuedRange_AreRejected() =>
        IbanGenerator.Valid.Select(Gen.OneOfConst("00", "01", "99"))
            .Sample((text, checkDigits) =>
                ErrorOf(text[..2] + checkDigits + text[4..]) == IbanError.InvalidChecksum);

    [Fact]
    public void ArbitraryText_NeverThrows() =>
        Gen.String.Sample(text => Iban.TryParse(text, out var iban) == (iban is not null));

    private static IbanError ErrorOf(string text) =>
        Iban.TryParse(text, out _, out var error) ? IbanError.None : error;
}
