namespace SepaKit.Pain001;

/// <summary>What a payment is for (<c>RmtInf</c>). SEPA allows either one text or one creditor reference.</summary>
public sealed record RemittanceInformation
{
    /// <summary>Free texts (<c>Ustrd</c>).</summary>
    public EquatableList<string> Texts { get; init; } = [];

    /// <summary>References that the creditor assigned, for example <c>RF18539007547034</c> (<c>Strd/CdtrRefInf</c>).</summary>
    public EquatableList<CreditorReference> CreditorReferences { get; init; } = [];

    /// <summary>Creates remittance information with one text.</summary>
    public static RemittanceInformation FromText(string text) => new() { Texts = [text] };

    /// <summary>Creates remittance information with one creditor reference.</summary>
    public static RemittanceInformation FromCreditorReference(CreditorReference reference) =>
        new() { CreditorReferences = [reference] };
}
