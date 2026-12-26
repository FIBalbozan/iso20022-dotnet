namespace SepaKit.Camt053;

/// <summary>One transaction behind an entry (<c>TxDtls</c>).</summary>
public sealed record TransactionDetails
{
    /// <summary>The identification of the message that started the payment (<c>Refs/MsgId</c>).</summary>
    public string? MessageId { get; init; }

    /// <summary>The identification of the batch in that message (<c>Refs/PmtInfId</c>).</summary>
    public string? PaymentInformationId { get; init; }

    /// <summary>The reference between the debtor and its bank (<c>Refs/InstrId</c>).</summary>
    public string? InstructionId { get; init; }

    /// <summary>The reference that the debtor assigned for the creditor (<c>Refs/EndToEndId</c>).</summary>
    public string? EndToEndId { get; init; }

    /// <summary>The unique reference of the payment at all banks (<c>Refs/UETR</c>, since version 08).</summary>
    public string? Uetr { get; init; }

    /// <summary>The reference that the first bank assigned (<c>Refs/TxId</c>).</summary>
    public string? TransactionId { get; init; }

    /// <summary>The direct debit mandate (<c>Refs/MndtId</c>).</summary>
    public string? MandateId { get; init; }

    /// <summary>The reference that the bank of the account assigned (<c>Refs/AcctSvcrRef</c>).</summary>
    public string? ServicerReference { get; init; }

    /// <summary>The amount of the transaction (<c>Amt</c> since version 08, otherwise <c>AmtDtls/TxAmt/Amt</c>).</summary>
    public Money? Amount { get; init; }

    /// <summary>
    /// Whether money was received or paid, or null if the message only says it for the whole entry
    /// (<c>CdtDbtInd</c>, since version 08).
    /// </summary>
    public CreditDebit? Direction { get; init; }

    /// <summary>The party that pays (<c>RltdPties/Dbtr</c>).</summary>
    public TransactionParty? Debtor { get; init; }

    /// <summary>The party that receives the money (<c>RltdPties/Cdtr</c>).</summary>
    public TransactionParty? Creditor { get; init; }

    /// <summary>
    /// The other party of the transaction: either <see cref="Debtor"/> or <see cref="Creditor"/>.
    /// </summary>
    /// <remarks>
    /// If one of them has the account of the statement, it is the other one. Otherwise it is the debtor of
    /// money received and the creditor of money paid. For a reversal it is the opposite, because it
    /// repeats the parties of the original transaction.
    /// </remarks>
    public TransactionParty? Counterparty { get; init; }

    /// <summary>The purpose code, for example <c>SALA</c> for a salary (<c>Purp/Cd</c>).</summary>
    public string? Purpose { get; init; }

    /// <summary>What the payment is for (<c>RmtInf</c>).</summary>
    public RemittanceInformation? Remittance { get; init; }

    /// <summary>Why the payment was returned, for example <c>AC04</c> for a closed account (<c>RtrInf/Rsn/Cd</c>).</summary>
    public string? ReturnReason { get; init; }

    /// <summary>More information as text (<c>AddtlTxInf</c>).</summary>
    public string? AdditionalInformation { get; init; }
}
