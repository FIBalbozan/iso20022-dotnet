namespace SepaKit.Pain001;

/// <summary>Who pays the charges of a transfer.</summary>
public enum ChargeBearer
{
    /// <summary>Everyone pays what the service level says (<c>SLEV</c>).</summary>
    ServiceLevel,

    /// <summary>The debtor pays everything (<c>DEBT</c>).</summary>
    Debtor,

    /// <summary>The creditor pays everything (<c>CRED</c>).</summary>
    Creditor,

    /// <summary>The debtor and the creditor each pay the charges on their side (<c>SHAR</c>).</summary>
    Shared,
}
