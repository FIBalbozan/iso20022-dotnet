namespace SepaKit.Camt053;

/// <summary>Everything in a statement that comes before its entries.</summary>
public sealed record StatementHeader
{
    /// <summary>The identification of the statement (<c>Id</c>).</summary>
    public required string Id { get; init; }

    /// <summary>
    /// The number of this page, if the bank splits the statement (<c>StmtPgntn/PgNb</c>, since version 08).
    /// See also <see cref="MessageHeader.PageNumber"/>.
    /// </summary>
    public int? PageNumber { get; init; }

    /// <summary>Whether this is the last page (<c>StmtPgntn/LastPgInd</c>, since version 08).</summary>
    public bool? IsLastPage { get; init; }

    /// <summary>The number of the electronic statement (<c>ElctrncSeqNb</c>).</summary>
    public decimal? ElectronicSequenceNumber { get; init; }

    /// <summary>The number of the legal (paper) statement (<c>LglSeqNb</c>).</summary>
    public decimal? LegalSequenceNumber { get; init; }

    /// <summary>When the statement was created (<c>CreDtTm</c>).</summary>
    public IsoDateTime? CreatedAt { get; init; }

    /// <summary>The start of the period of the statement (<c>FrToDt/FrDtTm</c>).</summary>
    public IsoDateTime? From { get; init; }

    /// <summary>The end of the period of the statement (<c>FrToDt/ToDtTm</c>).</summary>
    public IsoDateTime? To { get; init; }

    /// <summary>The account (<c>Acct/Id</c>).</summary>
    public required AccountId Account { get; init; }

    /// <summary>The currency of the account (<c>Acct/Ccy</c>).</summary>
    public CurrencyCode? Currency { get; init; }

    /// <summary>The name of the account holder (<c>Acct/Ownr/Nm</c>).</summary>
    public string? OwnerName { get; init; }

    /// <summary>The bank that keeps the account (<c>Acct/Svcr</c>).</summary>
    public Bic? Servicer { get; init; }

    /// <summary>The balances (<c>Bal</c>).</summary>
    public required EquatableList<Balance> Balances { get; init; }
}
