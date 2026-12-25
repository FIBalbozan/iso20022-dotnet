namespace SepaKit.Pain001;

/// <summary>A postal address.</summary>
public sealed record PostalAddress
{
    /// <summary>The street (<c>StrtNm</c>).</summary>
    public string? StreetName { get; init; }

    /// <summary>The building number (<c>BldgNb</c>).</summary>
    public string? BuildingNumber { get; init; }

    /// <summary>The post code (<c>PstCd</c>).</summary>
    public string? PostCode { get; init; }

    /// <summary>The town (<c>TwnNm</c>).</summary>
    public string? TownName { get; init; }

    /// <summary>The ISO 3166-1 alpha-2 country code (<c>Ctry</c>).</summary>
    public string? Country { get; init; }

    /// <summary>Lines of an address that is not split into its parts (<c>AdrLine</c>).</summary>
    public EquatableList<string> Lines { get; init; } = [];
}
