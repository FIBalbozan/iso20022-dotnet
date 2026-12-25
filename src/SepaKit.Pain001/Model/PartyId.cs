namespace SepaKit.Pain001;

/// <summary>An identification of a party that was issued by an authority, a bank or another organisation.</summary>
/// <param name="Kind">Whether it identifies an organisation or a person.</param>
/// <param name="Value">The identification (<c>Othr/Id</c>).</param>
public sealed record PartyId(PartyKind Kind, string Value)
{
    /// <summary>The code of the identification scheme, for example <c>CUST</c> for a customer number (<c>SchmeNm/Cd</c>).</summary>
    public string? SchemeCode { get; init; }

    /// <summary>Who issued the identification (<c>Issr</c>).</summary>
    public string? Issuer { get; init; }
}
