namespace SepaKit;

/// <summary>The reason a text is not a valid IBAN.</summary>
public enum IbanError
{
    /// <summary>The IBAN is valid.</summary>
    None = 0,

    /// <summary>The text is null, empty or only white space.</summary>
    Empty,

    /// <summary>The text is not a country code and two check digits followed by letters and digits.</summary>
    InvalidStructure,

    /// <summary>The country code is not in the IBAN registry.</summary>
    UnknownCountry,

    /// <summary>The length is not the one the country uses.</summary>
    InvalidLength,

    /// <summary>The check digits do not match the rest of the IBAN.</summary>
    InvalidChecksum,
}
