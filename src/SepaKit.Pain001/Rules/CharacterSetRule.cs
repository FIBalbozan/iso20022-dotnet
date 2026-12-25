using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class CharacterSetRule() : Rule(Pain001RuleCodes.CharacterSet)
{
    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context) =>
        message.IdentifiersWithPath().Concat(message.FreeTextsWithPath())
            .Where(item => !SepaText.IsSupported(item.Text))
            .Select(item => Issue(
                item.Path,
                "The text contains characters that not every bank supports. SepaText.Transliterate can replace them."));
}
