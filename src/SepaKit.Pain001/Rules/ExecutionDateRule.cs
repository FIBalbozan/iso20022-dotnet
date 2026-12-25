using System.Globalization;
using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class ExecutionDateRule() : Rule(Pain001RuleCodes.ExecutionDate)
{
    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context)
    {
        var today = DateOnly.FromDateTime(context.TimeProvider.GetLocalNow().DateTime);
        return message.BatchesWithPath()
            .Where(item => item.Batch.RequestedExecutionDate < today)
            .Select(item => Issue(item.Path + "/ReqdExctnDt", string.Create(
                CultureInfo.InvariantCulture,
                $"The requested execution date {item.Batch.RequestedExecutionDate:yyyy-MM-dd} is in the past.")));
    }
}
