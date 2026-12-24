using System.Globalization;

namespace SepaKit;

/// <summary>An amount in a currency.</summary>
/// <remarks>
/// Any amount is accepted, including zero, negative amounts and more than two decimals. Whether an
/// amount is allowed in a message is decided by validation rules.
/// </remarks>
public sealed record Money
{
    /// <summary>Creates an amount in a currency.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="currency"/> is null.</exception>
    public Money(decimal amount, CurrencyCode currency)
    {
        ArgumentNullException.ThrowIfNull(currency);

        Amount = amount;
        Currency = currency;
    }

    /// <summary>The amount.</summary>
    public decimal Amount { get; }

    /// <summary>The currency.</summary>
    public CurrencyCode Currency { get; }

    /// <summary>Returns the amount and currency in a culture-independent format, for example <c>125.50 EUR</c>.</summary>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Amount} {Currency}");
}
