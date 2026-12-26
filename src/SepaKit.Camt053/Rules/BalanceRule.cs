using System.Globalization;
using SepaKit.Validation;

namespace SepaKit.Camt053.Rules;

internal sealed class BalanceRule : IStatementRule
{
    public string Code => Camt053RuleCodes.Balance;

    public StatementCheck Start(StatementHeader statement, string xpath, ValidationContext context) =>
        new Check(BookedBalances.Find(statement, xpath).Balances);

    // Does nothing if the statement cannot be checked. BalanceNotCheckableRule reports that.
    private sealed class Check(BookedBalances? balances) : StatementCheck
    {
        private decimal _sum;
        private bool _isNotCheckable;

        public override IEnumerable<ValidationIssue> CheckEntry(StatementEntry entry, string xpath)
        {
            // Nobody but the bank knows whether an entry with its own status is booked.
            _isNotCheckable |= entry.Status is null;
            if (entry.Status == EntryStatuses.Booked)
            {
                _sum += entry.SignedAmount;
                _isNotCheckable |= entry.Amount.Currency != balances?.Currency;
            }

            return [];
        }

        public override IEnumerable<ValidationIssue> Complete()
        {
            if (balances is null || _isNotCheckable)
            {
                yield break;
            }

            var expected = balances.Opening.SignedAmount + _sum;
            if (expected != balances.Closing.SignedAmount)
            {
                yield return new ValidationIssue(
                    ValidationSeverity.Error,
                    Camt053RuleCodes.Balance,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"The closing balance is {balances.Closing.SignedAmount}, but the opening balance {balances.Opening.SignedAmount} plus the booked entries {_sum} is {expected}."))
                {
                    XPath = balances.ClosingPath + "/Amt",
                };
            }
        }
    }
}
