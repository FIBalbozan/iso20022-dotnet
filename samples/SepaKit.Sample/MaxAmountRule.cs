using SepaKit.Pain001;
using SepaKit.Validation;

namespace SepaKit.Sample;

/// <summary>A rule of our own: large transfers need a second look, but they are not wrong.</summary>
internal sealed class MaxAmountRule(decimal maxAmount) : IValidationRule<Pain001Message>
{
    public string Code => "SAMPLE-001";

    public IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context) =>
        from batch in message.Batches
        from transfer in batch.Transfers
        where transfer.Amount.Amount > maxAmount
        select new ValidationIssue(
            ValidationSeverity.Warning, Code, $"The transfer {transfer.EndToEndId} is larger than {maxAmount} EUR.");
}
