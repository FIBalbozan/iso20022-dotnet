using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class IbanRule() : Rule(Pain001RuleCodes.Iban)
{
    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context)
    {
        var debtors = message.BatchesWithPath().Select(item => (Account: item.Batch.DebtorAccount, Path: item.Path + "/DbtrAcct"));
        var creditors = message.TransfersWithPath()
            .Where(item => item.Transfer.CreditorAccount is not null)
            .Select(item => (Account: item.Transfer.CreditorAccount!, Path: item.Path + "/CdtrAcct"));

        return debtors.Concat(creditors)
            .Where(item => item.Account.Iban is null)
            .Select(item => CreateIssue(item.Account, item.Path));
    }

    private ValidationIssue CreateIssue(AccountId account, string path)
    {
        if (!account.IsIban)
        {
            return Issue(path + "/Id/Othr/Id", "SEPA requires an IBAN, but the account has another identification.");
        }

        _ = Iban.TryParse(account.Value, out _, out var error);
        return Issue(path + "/Id/IBAN", Iban.Describe(error));
    }
}
