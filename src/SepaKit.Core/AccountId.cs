namespace SepaKit;

/// <summary>The identification of an account in a message: an IBAN or another account number.</summary>
/// <remarks>
/// A message can contain text that claims to be an IBAN but is not a valid one. This type keeps the
/// text, so that a validation rule can report it and the message can be written back unchanged.
/// </remarks>
public sealed record AccountId
{
    private AccountId(string value, bool isIban)
    {
        ArgumentNullException.ThrowIfNull(value);

        Value = value;
        IsIban = isIban;
        Iban = isIban && Iban.TryParse(value, out var iban) ? iban : null;
    }

    /// <summary>The account number as written in the message.</summary>
    public string Value { get; }

    /// <summary>True if the message presents the account number as an IBAN, even if it is not a valid one.</summary>
    public bool IsIban { get; }

    /// <summary>The IBAN, or null if the account number is not a valid IBAN.</summary>
    public Iban? Iban { get; }

    /// <summary>Creates an identification from a valid IBAN.</summary>
    public static AccountId FromIban(Iban iban)
    {
        ArgumentNullException.ThrowIfNull(iban);

        return new AccountId(iban.Value, isIban: true);
    }

    /// <summary>Creates an identification from a text that should be an IBAN but was not checked.</summary>
    public static AccountId FromUncheckedIban(string text) => new(text, isIban: true);

    /// <summary>Creates an identification from an account number that is not an IBAN.</summary>
    public static AccountId FromOther(string text) => new(text, isIban: false);

    /// <summary>Returns <see cref="Value"/>.</summary>
    public override string ToString() => Value;
}
