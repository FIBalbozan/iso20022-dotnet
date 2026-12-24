namespace SepaKit.Tests;

public class CurrencyCodeTests
{
    [Theory]
    [InlineData("EUR")]
    [InlineData(" eur ")]
    public void Parse_ValidText_IsNormalized(string text) =>
        CurrencyCode.Parse(text).ShouldBe(CurrencyCode.Eur);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("EU")]
    [InlineData("EURO")]
    [InlineData("E1R")]
    [InlineData("€UR")]
    public void TryParse_InvalidText_Fails(string? text)
    {
        CurrencyCode.TryParse(text, out var currency).ShouldBeFalse();

        currency.ShouldBeNull();
    }

    [Fact]
    public void Parse_InvalidText_Throws() => Should.Throw<FormatException>(() => CurrencyCode.Parse("EURO"));

    [Fact]
    public void Parse_Null_Throws() => Should.Throw<ArgumentNullException>(() => CurrencyCode.Parse(null!));
}
