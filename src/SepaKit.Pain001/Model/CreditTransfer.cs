namespace SepaKit.Pain001;

/// <summary>One transfer to one creditor (<c>CdtTrfTxInf</c>).</summary>
public sealed record CreditTransfer
{
    /// <summary>A reference for the bank only (<c>InstrId</c>).</summary>
    public string? InstructionId { get; init; }

    /// <summary>A reference that is passed on to the creditor (<c>EndToEndId</c>).</summary>
    public required string EndToEndId { get; init; }

    /// <summary>The service level code of this transfer. It is usually set on the batch instead.</summary>
    public string? ServiceLevel { get; init; }

    /// <summary>The category purpose code of this transfer. It is usually set on the batch instead.</summary>
    public string? CategoryPurpose { get; init; }

    /// <summary>The amount to transfer (<c>InstdAmt</c>).</summary>
    public required Money Amount { get; init; }

    /// <summary>Who pays the charges of this transfer. It is usually set on the batch instead.</summary>
    public ChargeBearer? ChargeBearer { get; init; }

    /// <summary>The party on whose behalf the debtor pays (<c>UltmtDbtr</c>).</summary>
    public Party? UltimateDebtor { get; init; }

    /// <summary>The bank of the creditor (<c>CdtrAgt</c>).</summary>
    public Bic? CreditorAgent { get; init; }

    /// <summary>The party that receives the money (<c>Cdtr</c>). SEPA requires it.</summary>
    public Party? Creditor { get; init; }

    /// <summary>The account to credit (<c>CdtrAcct</c>). SEPA requires it.</summary>
    public AccountId? CreditorAccount { get; init; }

    /// <summary>The party for which the creditor receives the money (<c>UltmtCdtr</c>).</summary>
    public Party? UltimateCreditor { get; init; }

    /// <summary>The purpose code, for example <c>SALA</c> for a salary (<c>Purp/Cd</c>).</summary>
    public string? Purpose { get; init; }

    /// <summary>What the payment is for (<c>RmtInf</c>).</summary>
    public RemittanceInformation? Remittance { get; init; }
}
