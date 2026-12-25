using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class RequiredPartiesRule() : Rule(Pain001RuleCodes.RequiredParties)
{
    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context)
    {
        foreach (var (batch, path) in message.BatchesWithPath())
        {
            if (string.IsNullOrWhiteSpace(batch.Debtor.Name))
            {
                yield return Issue(path + "/Dbtr/Nm", "The debtor has no name.");
            }
        }

        foreach (var (transfer, path) in message.TransfersWithPath())
        {
            if (string.IsNullOrWhiteSpace(transfer.Creditor?.Name))
            {
                yield return Issue(path + "/Cdtr/Nm", "The creditor has no name.");
            }

            if (transfer.CreditorAccount is null)
            {
                yield return Issue(path + "/CdtrAcct", "The creditor has no account.");
            }
        }
    }
}
