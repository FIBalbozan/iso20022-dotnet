namespace SepaKit.Pain001;

/// <summary>How money is moved.</summary>
public enum PaymentMethod
{
    /// <summary>A credit transfer (<c>TRF</c>).</summary>
    Transfer,

    /// <summary>A cheque (<c>CHK</c>).</summary>
    Cheque,

    /// <summary>A transfer advice (<c>TRA</c>).</summary>
    TransferAdvice,
}
