namespace SepaKit.Camt053;

/// <summary>The type of a transaction as an ISO 20022 code, a code of the bank, or both (<c>BkTxCd</c>).</summary>
public sealed record BankTransactionCode
{
    /// <summary>The domain, for example <c>PMNT</c> for payments (<c>Domn/Cd</c>).</summary>
    public string? Domain { get; init; }

    /// <summary>The family, for example <c>RCDT</c> for received credit transfers (<c>Domn/Fmly/Cd</c>).</summary>
    public string? Family { get; init; }

    /// <summary>The subfamily, for example <c>ESCT</c> for SEPA credit transfers (<c>Domn/Fmly/SubFmlyCd</c>).</summary>
    public string? SubFamily { get; init; }

    /// <summary>The code that the bank or a national standard defines (<c>Prtry/Cd</c>).</summary>
    public string? ProprietaryCode { get; init; }

    /// <summary>Who defined <see cref="ProprietaryCode"/> (<c>Prtry/Issr</c>).</summary>
    public string? ProprietaryIssuer { get; init; }
}
