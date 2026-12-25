namespace SepaKit.Pain001.Xml;

/// <summary>Converts between enum values and the codes in the schema.</summary>
internal static class Codes
{
    public static string ToCode(PaymentMethod method) => method switch
    {
        PaymentMethod.Transfer => "TRF",
        PaymentMethod.Cheque => "CHK",
        PaymentMethod.TransferAdvice => "TRA",
        _ => throw new ArgumentOutOfRangeException(nameof(method), method, null),
    };

    public static PaymentMethod ParsePaymentMethod(string code) => code switch
    {
        "TRF" => PaymentMethod.Transfer,
        "CHK" => PaymentMethod.Cheque,
        "TRA" => PaymentMethod.TransferAdvice,
        _ => throw new FormatException("Unknown payment method."),
    };

    public static string ToCode(ChargeBearer bearer) => bearer switch
    {
        ChargeBearer.ServiceLevel => "SLEV",
        ChargeBearer.Debtor => "DEBT",
        ChargeBearer.Creditor => "CRED",
        ChargeBearer.Shared => "SHAR",
        _ => throw new ArgumentOutOfRangeException(nameof(bearer), bearer, null),
    };

    public static ChargeBearer ParseChargeBearer(string code) => code switch
    {
        "SLEV" => ChargeBearer.ServiceLevel,
        "DEBT" => ChargeBearer.Debtor,
        "CRED" => ChargeBearer.Creditor,
        "SHAR" => ChargeBearer.Shared,
        _ => throw new FormatException("Unknown charge bearer."),
    };
}
