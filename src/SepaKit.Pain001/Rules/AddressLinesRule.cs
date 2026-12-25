using System.Globalization;
using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal sealed class AddressLinesRule() : Rule(Pain001RuleCodes.AddressLines)
{
    // The schema allows seven lines.
    private const int MaxLines = 2;

    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context) =>
        message.PartiesWithPath()
            .Where(item => item.Party.Address?.Lines.Count > MaxLines)
            .Select(item => Issue(item.Path + "/PstlAdr/AdrLine[3]", string.Create(
                CultureInfo.InvariantCulture,
                $"The address has {item.Party.Address!.Lines.Count} address lines. SEPA allows {MaxLines}.")));
}
