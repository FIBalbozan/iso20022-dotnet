using System.Globalization;
using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class AmountRule() : Rule(Pain001RuleCodes.Amount)
{
    private const decimal Min = 0.01m;
    private const decimal Max = 999999999.99m;
    private const int MaxDecimals = 2;

    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context) =>
        message.TransfersWithPath()
            .Where(item => item.Transfer.Amount.Amount is < Min or > Max || item.Transfer.Amount.Amount.Scale > MaxDecimals)
            .Select(item => Issue(item.Path + "/Amt/InstdAmt", string.Create(
                CultureInfo.InvariantCulture,
                $"The amount is {item.Transfer.Amount.Amount}. It must be between {Min} and {Max} with at most {MaxDecimals} decimals.")));
}
