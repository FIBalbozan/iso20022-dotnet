using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class UniqueBatchIdRule() : Rule(Pain001RuleCodes.UniqueBatchId)
{
    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context)
    {
        var known = new HashSet<string>(StringComparer.Ordinal);
        return message.BatchesWithPath()
            .Where(item => !known.Add(item.Batch.Id))
            .Select(item => Issue(
                item.Path + "/PmtInfId",
                $"Another batch in the message has the identification '{item.Batch.Id}'."));
    }
}
