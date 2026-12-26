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
        private bool _hasOtherCurrency;

        public override IEnumerable<ValidationIssue> CheckEntry(StatementEntry entry, string xpath)
        {
            if (entry.Status == EntryStatuses.Booked)
            {
                _sum += entry.SignedAmount;
                _hasOtherCurrency |= entry.Amount.Currency != balances?.Currency;
            }

            return [];
        }

        public override IEnumerable<ValidationIssue> Complete()
        {
            if (balances is null || _hasOtherCurrency)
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
