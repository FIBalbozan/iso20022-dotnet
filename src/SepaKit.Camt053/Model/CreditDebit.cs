namespace SepaKit.Camt053;

/// <summary>The direction of an amount, seen from the account holder.</summary>
public enum CreditDebit
{
    /// <summary>Money that the account receives, or a positive balance (<c>CRDT</c>).</summary>
    Credit,

    /// <summary>Money that leaves the account, or a negative balance (<c>DBIT</c>).</summary>
    Debit,
}
