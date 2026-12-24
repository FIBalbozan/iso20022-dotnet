namespace SepaKit.Tests;

/// <summary>The value objects can be used where generic code expects <see cref="IParsable{TSelf}"/>.</summary>
public class ParsableTests
{
    [Fact]
    public void Iban_IsParsable() => AssertParsable<Iban>("DE89370400440532013000");

    [Fact]
    public void Bic_IsParsable() => AssertParsable<Bic>("COBADEFFXXX");

    [Fact]
    public void CurrencyCode_IsParsable() => AssertParsable<CurrencyCode>("EUR");

    private static void AssertParsable<T>(string text)
        where T : IParsable<T>
    {
        T.Parse(text, null).ToString().ShouldBe(text);
        T.TryParse(text, null, out var parsed).ShouldBeTrue();
        parsed!.ToString().ShouldBe(text);
        T.TryParse("?", null, out _).ShouldBeFalse();
    }
}
