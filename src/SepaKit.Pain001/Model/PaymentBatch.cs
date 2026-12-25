namespace SepaKit.Pain001;

/// <summary>Transfers from one account on one day (<c>PmtInf</c>).</summary>
public sealed record PaymentBatch
{
    /// <summary>The identification of the batch, unique in the message (<c>PmtInfId</c>).</summary>
    public required string Id { get; init; }

    /// <summary>How the money is moved (<c>PmtMtd</c>). SEPA only allows <see cref="PaymentMethod.Transfer"/>.</summary>
    public PaymentMethod Method { get; init; } = PaymentMethod.Transfer;

    /// <summary>
    /// True to ask for one booking for the whole batch, false for one booking per transfer, or null to
    /// use what was agreed with the bank (<c>BtchBookg</c>).
    /// </summary>
    public bool? BatchBooking { get; init; }

    /// <summary>The number of transfers that the batch claims to contain (<c>NbOfTxs</c>).</summary>
    public long? DeclaredTransactionCount { get; init; }

    /// <summary>The sum of the amounts that the batch claims to contain (<c>CtrlSum</c>).</summary>
    public decimal? DeclaredControlSum { get; init; }

    /// <summary>The service level code (<c>PmtTpInf/SvcLvl/Cd</c>). SEPA only allows <c>SEPA</c>.</summary>
    public string? ServiceLevel { get; init; }

    /// <summary>The category purpose code, for example <c>SALA</c> for salaries (<c>PmtTpInf/CtgyPurp/Cd</c>).</summary>
    public string? CategoryPurpose { get; init; }

    /// <summary>The day on which the bank should make the transfers (<c>ReqdExctnDt</c>).</summary>
    public required DateOnly RequestedExecutionDate { get; init; }

    /// <summary>The party that pays (<c>Dbtr</c>).</summary>
    public required Party Debtor { get; init; }

    /// <summary>The account to debit (<c>DbtrAcct</c>).</summary>
    public required AccountId DebtorAccount { get; init; }

    /// <summary>The bank of the debtor (<c>DbtrAgt</c>), or null if only the IBAN is given.</summary>
    public Bic? DebtorAgent { get; init; }

    /// <summary>The party on whose behalf the debtor pays (<c>UltmtDbtr</c>).</summary>
    public Party? UltimateDebtor { get; init; }

    /// <summary>Who pays the charges (<c>ChrgBr</c>). SEPA only allows <see cref="ChargeBearer.ServiceLevel"/>.</summary>
    public ChargeBearer? ChargeBearer { get; init; }

    /// <summary>The transfers (<c>CdtTrfTxInf</c>).</summary>
    public required EquatableList<CreditTransfer> Transfers { get; init; }
}
