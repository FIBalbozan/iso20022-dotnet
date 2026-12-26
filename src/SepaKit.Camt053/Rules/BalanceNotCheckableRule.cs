using SepaKit.Validation;

namespace SepaKit.Camt053.Rules;

internal sealed class BalanceNotCheckableRule : IStatementRule
{
    public string Code => Camt053RuleCodes.BalanceNotCheckable;

    public StatementCheck Start(StatementHeader statement, string xpath, ValidationContext context)
    {
        var (balances, problem) = BookedBalances.Find(statement, xpath);
        return new Check(balances?.Currency, problem, xpath);
    }

    private sealed class Check(CurrencyCode? currency, string? problem, string statementPath) : StatementCheck
    {
        private bool _isReported;

        public override IEnumerable<ValidationIssue> CheckEntry(StatementEntry entry, string xpath)
        {
            if (currency is null || _isReported || entry.Status != EntryStatuses.Booked || entry.Amount.Currency == currency)
            {
                return [];
            }

            _isReported = true;
            return [Issue("A booked entry has another currency than the balances.", xpath + "/Amt")];
        }

        public override IEnumerable<ValidationIssue> Complete() => problem is null ? [] : [Issue(problem, statementPath)];

        private static ValidationIssue Issue(string reason, string xpath) =>
            new(
                ValidationSeverity.Warning,
                Camt053RuleCodes.BalanceNotCheckable,
                "The closing balance was not checked. " + reason)
            {
                XPath = xpath,
            };
    }
}
