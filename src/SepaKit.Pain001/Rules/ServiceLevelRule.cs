using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class ServiceLevelRule() : Rule(Pain001RuleCodes.ServiceLevel)
{
    private const string Sepa = "SEPA";

    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context)
    {
        var batches = message.BatchesWithPath().Select(item => (item.Batch.ServiceLevel, item.Path));
        var transfers = message.TransfersWithPath().Select(item => (item.Transfer.ServiceLevel, item.Path));

        return batches.Concat(transfers)
            .Where(item => item.ServiceLevel is not (null or Sepa))
            .Select(item => Issue(item.Path + "/PmtTpInf/SvcLvl/Cd", "The service level of a SEPA credit transfer must be SEPA."));
    }
}
