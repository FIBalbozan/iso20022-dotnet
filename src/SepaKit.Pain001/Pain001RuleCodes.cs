using SepaKit.Validation;

namespace SepaKit.Pain001;

/// <summary>
/// The codes of the built-in rules. Pass one to <see cref="RuleSet{TRule}.Disable"/> to switch the rule off.
/// </summary>
public static class Pain001RuleCodes
{
    /// <summary><c>NbOfTxs</c> is the actual number of transfers, in the message and in each batch.</summary>
    public const string TransactionCount = "CNT-001";

    /// <summary><c>CtrlSum</c> is exactly the sum of the amounts, in the message and in each batch.</summary>
    public const string ControlSum = "SUM-001";

    /// <summary>Accounts are identified by a valid IBAN.</summary>
    public const string Iban = "IBAN-001";

    /// <summary>Texts use only the characters that every bank in SEPA supports. See <see cref="SepaText"/>.</summary>
    public const string CharacterSet = "CHR-001";

    /// <summary>Identifications and references have 1 to 35 characters.</summary>
    public const string IdentifierLength = "ID-001";

    /// <summary>Identifications and references do not start or end with a slash and do not contain two in a row.</summary>
    public const string IdentifierSlashes = "ID-002";

    /// <summary><c>PmtInfId</c> is unique in the message.</summary>
    public const string UniqueBatchId = "ID-003";

    /// <summary><c>EndToEndId</c> is unique in the message, except for <c>NOTPROVIDED</c>. Reported as a warning.</summary>
    public const string UniqueEndToEndId = "ID-004";

    /// <summary>Amounts are between 0.01 and 999999999.99 and have at most two decimals.</summary>
    public const string Amount = "AMT-001";

    /// <summary>Amounts are in euro.</summary>
    public const string Currency = "AMT-002";

    /// <summary>The requested execution date is not in the past.</summary>
    public const string ExecutionDate = "DAT-001";

    /// <summary>The payment method is a transfer (<c>TRF</c>).</summary>
    public const string PaymentMethod = "SCT-001";

    /// <summary>The service level, if there is one, is <c>SEPA</c>.</summary>
    public const string ServiceLevel = "SCT-002";

    /// <summary>The charge bearer, if there is one, is <c>SLEV</c>.</summary>
    public const string ChargeBearer = "SCT-003";

    /// <summary>Debtors and creditors have a name, and every transfer has a creditor account.</summary>
    public const string RequiredParties = "PTY-001";

    /// <summary>Names have at most 70 characters.</summary>
    public const string NameLength = "PTY-002";

    /// <summary>Addresses have at most two address lines.</summary>
    public const string AddressLines = "PTY-003";

    /// <summary>Addresses have a town name and a country, as SEPA plans to require. Reported as a warning.</summary>
    public const string UnstructuredAddress = "PTY-004";

    /// <summary>A transfer has either one remittance text of at most 140 characters or one creditor reference.</summary>
    public const string Remittance = "RMT-001";

    /// <summary>
    /// The message contains an element that SepaKit does not read, so it was only checked against the
    /// schema. Reported as a warning by the validator itself; it is not a rule that can be disabled.
    /// </summary>
    public const string UnreadElement = "ELM-001";

    /// <summary>
    /// The message follows the schema but cannot be read, for example because it has an equivalent amount
    /// instead of an instructed amount. Reported by the validator itself; it is not a rule that can be disabled.
    /// </summary>
    public const string UnsupportedContent = "ELM-002";
}
