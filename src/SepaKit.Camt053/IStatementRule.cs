using SepaKit.Validation;

namespace SepaKit.Camt053;

/// <summary>A check that a statement must pass.</summary>
/// <remarks>
/// A statement can be too large for memory, so a rule sees one entry after the other. The rule itself can be
/// used by several threads at the same time; everything that it has to remember belongs in the
/// <see cref="StatementCheck"/>.
/// </remarks>
public interface IStatementRule : IRule
{
    /// <summary>Starts to check a statement.</summary>
    /// <param name="statement">The account, the balances and the other information about the statement.</param>
    /// <param name="xpath">The path of the statement. Add the path of the element that has a problem.</param>
    /// <param name="context">The clock and other information.</param>
    StatementCheck Start(StatementHeader statement, string xpath, ValidationContext context);
}
