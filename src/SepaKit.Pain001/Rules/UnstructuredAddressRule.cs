using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

/// <summary>
/// Finds addresses that consist only of lines. The European Payments Council plans to forbid them, but in
/// September 2026 it withdrew the end date (November 2026) without setting a new one. So this is a warning.
/// </summary>
internal sealed class UnstructuredAddressRule() : Rule(Pain001RuleCodes.UnstructuredAddress, ValidationSeverity.Warning)
{
    public override IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context) =>
        from item in message.PartiesWithPath()
        where item.Party.Address is { } address && (address.TownName is null || address.Country is null)
        select Issue(
            item.Path + "/PstlAdr",
            "The address has no town name (TwnNm) or no country (Ctry). SEPA plans to require both.");
}
