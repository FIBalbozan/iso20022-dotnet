namespace SepaKit.Camt053;

/// <summary>Common values of <see cref="Balance.Type"/>.</summary>
public static class BalanceTypes
{
    /// <summary>The booked balance at the start of the period.</summary>
    public const string OpeningBooked = "OPBD";

    /// <summary>The booked balance at the end of the period.</summary>
    public const string ClosingBooked = "CLBD";

    /// <summary>The closing booked balance of the previous statement.</summary>
    public const string PreviouslyClosedBooked = "PRCD";

    /// <summary>The booked balance in the middle of the period.</summary>
    public const string InterimBooked = "ITBD";

    /// <summary>The amount that the account holder can use at the end of the period.</summary>
    public const string ClosingAvailable = "CLAV";

    /// <summary>The amount that the account holder can use on a later day.</summary>
    public const string ForwardAvailable = "FWAV";
}
