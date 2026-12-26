namespace SepaKit.Camt053;

/// <summary>A debtor or creditor of a transaction: a person, an organisation or, since version 08, a bank.</summary>
public sealed record TransactionParty
{
    /// <summary>The name (<c>Nm</c>).</summary>
    public string? Name { get; init; }

    /// <summary>The account (<c>DbtrAcct</c> or <c>CdtrAcct</c>).</summary>
    public AccountId? Account { get; init; }

    /// <summary>The bank (<c>DbtrAgt</c> or <c>CdtrAgt</c>), or the party itself if it is a bank.</summary>
    public Bic? Agent { get; init; }
}
