namespace SepaKit.Pain001;

/// <summary>A reference that the creditor assigned, so that the payment can be matched automatically.</summary>
/// <param name="Value">The reference (<c>Ref</c>).</param>
/// <param name="Issuer">Who defined the format, for example <c>ISO</c> for ISO 11649 references (<c>Issr</c>).</param>
public sealed record CreditorReference(string Value, string? Issuer = null);
