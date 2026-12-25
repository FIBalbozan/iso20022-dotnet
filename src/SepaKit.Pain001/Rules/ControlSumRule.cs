using System.Globalization;
using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class ControlSumRule() : Rule(Pain001RuleCodes.ControlSum)
{
    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context)
    {
        var total = message.Batches.Sum(SumOf);
        if (message.DeclaredControlSum is { } declaredTotal && declaredTotal != total)
        {
            yield return CreateIssue(MessagePaths.GroupHeader, declaredTotal, total);
        }

        foreach (var (batch, path) in message.BatchesWithPath())
        {
            if (batch.DeclaredControlSum is { } declared && declared != SumOf(batch))
            {
                yield return CreateIssue(path, declared, SumOf(batch));
            }
        }
    }

    // The control sum ignores currencies: it only protects against lost or changed transactions.
    private static decimal SumOf(PaymentBatch batch) => batch.Transfers.Sum(transfer => transfer.Amount.Amount);

    private ValidationIssue CreateIssue(string path, decimal declared, decimal actual) =>
        Issue(path + "/CtrlSum", string.Create(
            CultureInfo.InvariantCulture,
            $"The control sum is {declared}, but the sum of the amounts is {actual}."));
}
