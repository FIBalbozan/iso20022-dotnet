namespace SepaKit.Pain001;

/// <summary>Creates a batch of SEPA credit transfers. Get an instance from <see cref="Pain001Builder.AddBatch"/>.</summary>
public sealed class PaymentBatchBuilder
{
    private const string SepaServiceLevel = "SEPA";
    private const int MaxAmountDecimals = 2;

    private readonly string _id;
    private readonly List<CreditTransfer> _transfers = [];
    private Party? _debtor;
    private Iban? _debtorIban;
    private Bic? _debtorBic;
    private Party? _ultimateDebtor;
    private DateOnly? _executionDate;
    private bool? _batchBooking;
    private string? _categoryPurpose;

    internal PaymentBatchBuilder(string id) => _id = id;

    /// <summary>Sets the name and account of the party that pays.</summary>
    /// <param name="name">The name of the account holder.</param>
    /// <param name="iban">The account to debit.</param>
    /// <param name="bic">The bank of the debtor. Most banks do not need it.</param>
    public PaymentBatchBuilder Debtor(string name, Iban iban, Bic? bic = null) =>
        Debtor(new Party { Name = name }, iban, bic);

    /// <summary>Sets the party that pays and its account.</summary>
    /// <param name="party">The account holder.</param>
    /// <param name="iban">The account to debit.</param>
    /// <param name="bic">The bank of the debtor. Most banks do not need it.</param>
    public PaymentBatchBuilder Debtor(Party party, Iban iban, Bic? bic = null)
    {
        ArgumentNullException.ThrowIfNull(party);
        ArgumentNullException.ThrowIfNull(iban);

        _debtor = party;
        _debtorIban = iban;
        _debtorBic = bic;
        return this;
    }

    /// <summary>Sets the party on whose behalf the debtor pays.</summary>
    public PaymentBatchBuilder UltimateDebtor(Party party)
    {
        ArgumentNullException.ThrowIfNull(party);

        _ultimateDebtor = party;
        return this;
    }

    /// <summary>Sets the day on which the bank should make the transfers.</summary>
    public PaymentBatchBuilder ExecuteOn(DateOnly date)
    {
        _executionDate = date;
        return this;
    }

    /// <summary>Asks for one booking for the whole batch (true) or one booking per transfer (false).</summary>
    public PaymentBatchBuilder BatchBooking(bool value)
    {
        _batchBooking = value;
        return this;
    }

    /// <summary>Sets the category purpose code, for example <c>SALA</c> for salaries.</summary>
    public PaymentBatchBuilder CategoryPurpose(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        _categoryPurpose = code;
        return this;
    }

    /// <summary>Adds a transfer in euro.</summary>
    /// <param name="endToEndId">A reference that is passed on to the creditor.</param>
    /// <param name="amount">The amount in euro.</param>
    /// <param name="creditorName">The name of the party that receives the money.</param>
    /// <param name="creditorIban">The account to credit.</param>
    /// <param name="remittanceText">What the payment is for, or null.</param>
    public PaymentBatchBuilder AddTransfer(
        string endToEndId,
        decimal amount,
        string creditorName,
        Iban creditorIban,
        string? remittanceText = null) =>
        AddTransfer(new CreditTransfer
        {
            EndToEndId = endToEndId,
            Amount = new Money(amount, CurrencyCode.Eur),
            Creditor = new Party { Name = creditorName },
            CreditorAccount = AccountId.FromIban(creditorIban),
            Remittance = remittanceText is null ? null : RemittanceInformation.FromText(remittanceText),
        });

    /// <summary>Adds a transfer with all details.</summary>
    /// <remarks>Zeros after the second decimal are removed from the amount, because banks reject them.</remarks>
    public PaymentBatchBuilder AddTransfer(CreditTransfer transfer)
    {
        ArgumentNullException.ThrowIfNull(transfer);

        _transfers.Add(transfer with { Amount = RemoveExtraZeros(transfer.Amount) });
        return this;
    }

    internal PaymentBatch Build()
    {
        if (_debtor is null || _debtorIban is null)
        {
            throw new InvalidOperationException($"The batch '{_id}' has no debtor. Call Debtor.");
        }

        if (_transfers.Count == 0)
        {
            throw new InvalidOperationException($"The batch '{_id}' has no transfers. Call AddTransfer.");
        }

        return new PaymentBatch
        {
            Id = _id,
            BatchBooking = _batchBooking,
            DeclaredTransactionCount = _transfers.Count,
            DeclaredControlSum = _transfers.Sum(transfer => transfer.Amount.Amount),
            ServiceLevel = SepaServiceLevel,
            CategoryPurpose = _categoryPurpose,
            RequestedExecutionDate = _executionDate
                ?? throw new InvalidOperationException($"The batch '{_id}' has no execution date. Call ExecuteOn."),
            Debtor = _debtor,
            DebtorAccount = AccountId.FromIban(_debtorIban),
            DebtorAgent = _debtorBic,
            UltimateDebtor = _ultimateDebtor,
            ChargeBearer = ChargeBearer.ServiceLevel,
            Transfers = [.. _transfers],
        };
    }

    // 10.0000 is a common result of reading a database column. An amount that really has more
    // decimals is kept, so that validation reports it instead of rounding money without notice.
    private static Money RemoveExtraZeros(Money money)
    {
        var rounded = decimal.Round(money.Amount, MaxAmountDecimals);
        return money.Amount.Scale > MaxAmountDecimals && rounded == money.Amount
            ? new Money(rounded, money.Currency)
            : money;
    }
}
