using System.Globalization;
using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class RemittanceRule() : Rule(Pain001RuleCodes.Remittance)
{
    private const int MaxTextLength = 140;

    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context)
    {
        foreach (var (transfer, path) in message.TransfersWithPath())
        {
            if (transfer.Remittance is not { } remittance)
            {
                continue;
            }

            if (remittance.Texts.Count + remittance.CreditorReferences.Count > 1)
            {
                yield return Issue(path + "/RmtInf", "SEPA allows either one remittance text or one creditor reference.");
            }

            if (remittance.Texts.Any(text => text.Length > MaxTextLength))
            {
                yield return Issue(path + "/RmtInf/Ustrd", string.Create(
                    CultureInfo.InvariantCulture,
                    $"The remittance text has more than {MaxTextLength} characters."));
            }
        }
    }
}
