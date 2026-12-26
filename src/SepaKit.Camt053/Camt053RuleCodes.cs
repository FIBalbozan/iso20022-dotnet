using SepaKit.Validation;

namespace SepaKit.Camt053;

/// <summary>
/// The codes of the built-in rules. Pass one to <see cref="RuleSet{TRule}.Disable"/> to switch the rule off.
/// </summary>
public static class Camt053RuleCodes
{
    /// <summary>The opening balance plus the booked entries is exactly the closing balance.</summary>
    public const string Balance = "BAL-001";

    /// <summary>
    /// The statement has what <see cref="Balance"/> needs: one opening balance, one closing balance, one
    /// currency and no status that the bank defined itself. Reported as a warning, because it is normal if a statement is split over several messages.
    /// </summary>
    public const string BalanceNotCheckable = "BAL-002";

    /// <summary>Accounts that are identified by an IBAN have a valid one.</summary>
    public const string Iban = "IBAN-001";

    /// <summary>
    /// The message follows the schema but cannot be read. Reported by the validator itself; it is not a rule
    /// that can be disabled.
    /// </summary>
    public const string UnsupportedContent = "ELM-002";
}
