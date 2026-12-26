using SepaKit.Shared;

namespace SepaKit.Camt053.Rules;

/// <summary>The balances at the start and the end of a statement.</summary>
internal sealed record BookedBalances(Balance Opening, Balance Closing, string ClosingPath)
{
    public CurrencyCode Currency => Closing.Amount.Currency;

    /// <summary>
    /// Finds the balances. The closing balance of the previous statement replaces a missing opening balance.
    /// </summary>
    /// <returns>The balances, or null and the reason why the statement cannot be checked.</returns>
    public static (BookedBalances? Balances, string? Problem) Find(StatementHeader statement, string xpath)
    {
        var opening = OfType(statement, BalanceTypes.OpeningBooked);
        if (opening.Count == 0)
        {
            opening = OfType(statement, BalanceTypes.PreviouslyClosedBooked);
        }

        var closing = OfType(statement, BalanceTypes.ClosingBooked);
        if (opening.Count != 1 || closing.Count != 1)
        {
            return (null, "The statement does not have exactly one opening balance (OPBD or PRCD) and one closing balance (CLBD).");
        }

        if (opening[0].Balance.Amount.Currency != closing[0].Balance.Amount.Currency)
        {
            return (null, "The opening and the closing balance have different currencies.");
        }

        var closingPath = XPathSteps.Append(xpath, "Bal", closing[0].Index + 1);
        return (new BookedBalances(opening[0].Balance, closing[0].Balance, closingPath), null);
    }

    private static List<(Balance Balance, int Index)> OfType(StatementHeader statement, string type) =>
        statement.Balances
            .Select((balance, index) => (balance, index))
            .Where(item => item.balance.Type == type)
            .ToList();
}
