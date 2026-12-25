namespace SepaKit.Pain001;

/// <summary>A person or an organisation.</summary>
public sealed record Party
{
    /// <summary>The name (<c>Nm</c>).</summary>
    public string? Name { get; init; }

    /// <summary>The address (<c>PstlAdr</c>).</summary>
    public PostalAddress? Address { get; init; }

    /// <summary>An identification other than the name (<c>Id</c>).</summary>
    public PartyId? Id { get; init; }
}
