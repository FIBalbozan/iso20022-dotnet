namespace SepaKit.Camt053;

/// <summary>A balance of the account (<c>Bal</c>).</summary>
public sealed record Balance
{
    /// <summary>
    /// The type, for example <see cref="BalanceTypes.OpeningBooked"/>, or null if the bank uses its own type.
    /// </summary>
    public string? Type { get; init; }

    /// <summary>The type that the bank defined itself (<c>Tp/CdOrPrtry/Prtry</c>).</summary>
    public string? ProprietaryType { get; init; }

    /// <summary>The amount without a sign (<c>Amt</c>).</summary>
    public required Money Amount { get; init; }

    /// <summary>Whether the balance is positive (credit) or negative (debit) (<c>CdtDbtInd</c>).</summary>
    public required CreditDebit Direction { get; init; }

    /// <summary>The amount, negative if <see cref="Direction"/> is <see cref="CreditDebit.Debit"/>.</summary>
    public decimal SignedAmount => Direction == CreditDebit.Credit ? Amount.Amount : -Amount.Amount;

    /// <summary>The day of the balance. If the message has a time as well, it is left out (<c>Dt</c>).</summary>
    public required DateOnly Date { get; init; }
}
