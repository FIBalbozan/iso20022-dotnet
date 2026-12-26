using SepaKit.Validation;

namespace SepaKit.Camt053;

/// <summary>The work of one <see cref="IStatementRule"/> on one statement.</summary>
/// <remarks>
/// If an issue has an XPath but no line number, the validator looks up the line number.
/// </remarks>
public abstract class StatementCheck
{
    /// <summary>Checks the next entry. By default nothing is checked.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="xpath">The path of the entry.</param>
    public virtual IEnumerable<ValidationIssue> CheckEntry(StatementEntry entry, string xpath) => [];

    /// <summary>Checks the statement after its last entry. By default nothing is checked.</summary>
    public virtual IEnumerable<ValidationIssue> Complete() => [];
}
