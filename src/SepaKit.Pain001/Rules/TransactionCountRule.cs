using System.Globalization;
using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class TransactionCountRule() : Rule(Pain001RuleCodes.TransactionCount)
{
    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context)
    {
        var total = message.Batches.Sum(batch => (long)batch.Transfers.Count);
        if (message.DeclaredTransactionCount != total)
        {
            yield return CreateIssue(MessagePaths.GroupHeader, message.DeclaredTransactionCount, total, "message");
        }

        foreach (var (batch, path) in message.BatchesWithPath())
        {
            if (batch.DeclaredTransactionCount is { } declared && declared != batch.Transfers.Count)
            {
                yield return CreateIssue(path, declared, batch.Transfers.Count, "batch");
            }
        }
    }

    private ValidationIssue CreateIssue(string path, long declared, long actual, string part) =>
        Issue(path + "/NbOfTxs", string.Create(
            CultureInfo.InvariantCulture,
            $"The number of transactions is {declared}, but the {part} contains {actual}."));
}
