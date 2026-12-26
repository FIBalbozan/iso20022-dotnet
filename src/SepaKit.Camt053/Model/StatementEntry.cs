namespace SepaKit.Camt053;

/// <summary>One line of a statement (<c>Ntry</c>).</summary>
public sealed record StatementEntry
{
    /// <summary>The reference of the entry (<c>NtryRef</c>).</summary>
    public string? Reference { get; init; }

    /// <summary>The amount without a sign (<c>Amt</c>).</summary>
    public required Money Amount { get; init; }

    /// <summary>Whether money was received or paid (<c>CdtDbtInd</c>).</summary>
    public required CreditDebit Direction { get; init; }

    /// <summary>The amount, negative if <see cref="Direction"/> is <see cref="CreditDebit.Debit"/>.</summary>
    public decimal SignedAmount => Direction == CreditDebit.Credit ? Amount.Amount : -Amount.Amount;

    /// <summary>
    /// True if the entry reverses an earlier one (<c>RvslInd</c>). <see cref="Direction"/> is the direction
    /// of this entry, not of the original one.
    /// </summary>
    public bool IsReversal { get; init; }

    /// <summary>
    /// The status, for example <see cref="EntryStatuses.Booked"/>, or null if the bank uses its own status (<c>Sts</c>).
    /// </summary>
    public string? Status { get; init; }

    /// <summary>The status that the bank defined itself (<c>Sts/Prtry</c>, since version 08).</summary>
    public string? ProprietaryStatus { get; init; }

    /// <summary>The booking day. If the message has a time as well, it is left out (<c>BookgDt</c>).</summary>
    public DateOnly? BookingDate { get; init; }

    /// <summary>The day from which the amount counts for interest (<c>ValDt</c>).</summary>
    public DateOnly? ValueDate { get; init; }

    /// <summary>The reference that the bank assigned (<c>AcctSvcrRef</c>).</summary>
    public string? ServicerReference { get; init; }

    /// <summary>The type of the transaction (<c>BkTxCd</c>).</summary>
    public required BankTransactionCode TransactionCode { get; init; }

    /// <summary>More information as text (<c>AddtlNtryInf</c>).</summary>
    public string? AdditionalInformation { get; init; }

    /// <summary>
    /// The transactions behind the entry (<c>NtryDtls/TxDtls</c>): usually one, several if the bank booked a
    /// batch as one amount, and none if the bank does not provide them.
    /// </summary>
    public EquatableList<TransactionDetails> Transactions { get; init; } = [];
}
