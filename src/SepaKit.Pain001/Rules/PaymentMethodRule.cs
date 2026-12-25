using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class PaymentMethodRule() : Rule(Pain001RuleCodes.PaymentMethod)
{
    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context) =>
        message.BatchesWithPath()
            .Where(item => item.Batch.Method != PaymentMethod.Transfer)
            .Select(item => Issue(item.Path + "/PmtMtd", "The payment method of a SEPA credit transfer must be TRF."));
}
