namespace SepaKit.Pain001;

/// <summary>A customer credit transfer initiation: a request to a bank to make payments.</summary>
/// <remarks>
/// The model is the same for all versions of the message. It contains the elements that SEPA credit
/// transfers use. Use <see cref="Pain001Builder"/> to create a message with correct totals.
/// </remarks>
public sealed record Pain001Message
{
    /// <summary>The identification of the message, chosen by the sender (<c>MsgId</c>).</summary>
    public required string MessageId { get; init; }

    /// <summary>When the message was created (<c>CreDtTm</c>).</summary>
    public required IsoDateTime CreatedAt { get; init; }

    /// <summary>The number of transfers that the message claims to contain (<c>NbOfTxs</c>).</summary>
    public required long DeclaredTransactionCount { get; init; }

    /// <summary>The sum of all amounts that the message claims to contain (<c>CtrlSum</c>).</summary>
    public decimal? DeclaredControlSum { get; init; }

    /// <summary>The party that sends the message (<c>InitgPty</c>).</summary>
    public required Party InitiatingParty { get; init; }

    /// <summary>The batches of transfers (<c>PmtInf</c>).</summary>
    public required EquatableList<PaymentBatch> Batches { get; init; }
}
