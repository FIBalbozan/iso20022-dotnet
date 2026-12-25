using System.Globalization;
using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class IdentifierLengthRule() : Rule(Pain001RuleCodes.IdentifierLength)
{
    private const int MaxLength = 35;

    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context) =>
        message.IdentifiersWithPath()
            .Where(item => item.Text.Length is 0 or > MaxLength)
            .Select(item => Issue(item.Path, string.Create(
                CultureInfo.InvariantCulture,
                $"The identification has {item.Text.Length} characters. It must have 1 to {MaxLength}.")));
}
