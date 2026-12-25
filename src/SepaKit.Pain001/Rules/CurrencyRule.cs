using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class CurrencyRule() : Rule(Pain001RuleCodes.Currency)
{
    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context) =>
        message.TransfersWithPath()
            .Where(item => item.Transfer.Amount.Currency != CurrencyCode.Eur)
            .Select(item => Issue(
                item.Path + "/Amt/InstdAmt",
                $"The currency is {item.Transfer.Amount.Currency}, but SEPA transfers are always in EUR."));
}
