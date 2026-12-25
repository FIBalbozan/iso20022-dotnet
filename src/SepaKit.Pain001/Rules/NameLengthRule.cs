using System.Globalization;
using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class NameLengthRule() : Rule(Pain001RuleCodes.NameLength)
{
    // The schema allows 140 characters.
    private const int MaxLength = 70;

    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context) =>
        message.PartiesWithPath()
            .Where(item => item.Party.Name?.Length > MaxLength)
            .Select(item => Issue(item.Path + "/Nm", string.Create(
                CultureInfo.InvariantCulture,
                $"The name has {item.Party.Name!.Length} characters. SEPA allows {MaxLength}.")));
}
