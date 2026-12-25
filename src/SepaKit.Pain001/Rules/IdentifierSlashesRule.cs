using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

/// <summary>See section 1.4 of EPC132-08.</summary>
internal sealed class IdentifierSlashesRule() : Rule(Pain001RuleCodes.IdentifierSlashes)
{
    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context) =>
        message.IdentifiersWithPath()
            .Where(item => item.Text.StartsWith('/')
                || item.Text.EndsWith('/')
                || item.Text.Contains("//", StringComparison.Ordinal))
            .Select(item => Issue(
                item.Path,
                "An identification must not start or end with a slash or contain two slashes in a row."));
}
