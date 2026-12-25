using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class ChargeBearerRule() : Rule(Pain001RuleCodes.ChargeBearer)
{
    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context)
    {
        var batches = message.BatchesWithPath().Select(item => (item.Batch.ChargeBearer, item.Path));
        var transfers = message.TransfersWithPath().Select(item => (item.Transfer.ChargeBearer, item.Path));

        return batches.Concat(transfers)
            .Where(item => item.ChargeBearer is not (null or ChargeBearer.ServiceLevel))
            .Select(item => Issue(item.Path + "/ChrgBr", "The charge bearer of a SEPA credit transfer must be SLEV."));
    }
}
