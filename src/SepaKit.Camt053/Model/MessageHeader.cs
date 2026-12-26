namespace SepaKit.Camt053;

/// <summary>Information about the message that contains the statements (<c>GrpHdr</c>).</summary>
public sealed record MessageHeader
{
    /// <summary>The identification of the message, chosen by the bank (<c>MsgId</c>).</summary>
    public required string MessageId { get; init; }

    /// <summary>When the message was created (<c>CreDtTm</c>).</summary>
    public required IsoDateTime CreatedAt { get; init; }

    /// <summary>The number of this page, if the bank splits a statement over several messages (<c>MsgPgntn/PgNb</c>).</summary>
    public int? PageNumber { get; init; }

    /// <summary>Whether this is the last page (<c>MsgPgntn/LastPgInd</c>).</summary>
    public bool? IsLastPage { get; init; }
}
