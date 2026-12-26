namespace SepaKit.Camt053;

/// <summary>Common values of <see cref="StatementEntry.Status"/>.</summary>
public static class EntryStatuses
{
    /// <summary>The entry is booked and part of the booked balance.</summary>
    public const string Booked = "BOOK";

    /// <summary>The entry is not booked yet.</summary>
    public const string Pending = "PDNG";

    /// <summary>The entry is only for information.</summary>
    public const string Information = "INFO";
}
