using SepaKit.Validation;

namespace SepaKit.Camt053.Rules;

internal sealed class IbanRule : IStatementRule
{
    public string Code => Camt053RuleCodes.Iban;

    public StatementCheck Start(StatementHeader statement, string xpath, ValidationContext context) =>
        new Check(statement.Account, xpath);

    private sealed class Check(AccountId statementAccount, string statementPath) : StatementCheck
    {
        public override IEnumerable<ValidationIssue> CheckEntry(StatementEntry entry, string xpath)
        {
            // Paths need the position of each transaction, which the model does not keep if the bank uses
            // several NtryDtls elements. The path of the entry is always correct.
            return entry.Transactions
                .SelectMany(transaction => new[] { transaction.Debtor?.Account, transaction.Creditor?.Account })
                .SelectMany(account => CheckAccount(account, xpath));
        }

        public override IEnumerable<ValidationIssue> Complete() =>
            CheckAccount(statementAccount, statementPath + "/Acct/Id/IBAN");

        private static IEnumerable<ValidationIssue> CheckAccount(AccountId? account, string xpath)
        {
            if (account is { IsIban: true, Iban: null })
            {
                _ = Iban.TryParse(account.Value, out _, out var error);
                yield return new ValidationIssue(ValidationSeverity.Error, Camt053RuleCodes.Iban, Iban.Describe(error)) { XPath = xpath };
            }
        }
    }
}
