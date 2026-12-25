using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

/// <summary>
/// Only a warning: ISO 20022 says that the identification is unique, but the EPC guidelines do not tell
/// banks to reject duplicates.
/// </summary>
internal sealed class UniqueEndToEndIdRule() : Rule(Pain001RuleCodes.UniqueEndToEndId, ValidationSeverity.Warning)
{
    private const string NotProvided = "NOTPROVIDED";

    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context)
    {
        var known = new HashSet<string>(StringComparer.Ordinal);
        return message.TransfersWithPath()
            .Where(item => item.Transfer.EndToEndId != NotProvided && !known.Add(item.Transfer.EndToEndId))
            .Select(item => Issue(
                item.Path + "/PmtId/EndToEndId",
                $"Another transfer in the message has the identification '{item.Transfer.EndToEndId}'."));
    }
}
