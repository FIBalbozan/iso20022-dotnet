using System.Globalization;

namespace SepaKit.Tests;

public class MoneyTests
{
    [Fact]
    public void Equality_ComparesAmountAndCurrency()
    {
        var money = new Money(10.5m, CurrencyCode.Eur);

        money.ShouldBe(new Money(10.50m, CurrencyCode.Eur));
        money.ShouldNotBe(new Money(10.5m, CurrencyCode.Parse("CHF")));
        money.ShouldNotBe(new Money(10.51m, CurrencyCode.Eur));
    }

    [Fact]
    public void ToString_DoesNotDependOnCulture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            new Money(1234.50m, CurrencyCode.Eur).ToString().ShouldBe("1234.50 EUR");
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Constructor_NullCurrency_Throws() =>
        Should.Throw<ArgumentNullException>(() => new Money(1m, null!));
}
