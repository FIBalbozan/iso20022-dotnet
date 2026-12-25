namespace SepaKit;

/// <summary>A message cannot be read because it is malformed, incomplete or of an unsupported type.</summary>
public sealed class MessageFormatException : FormatException
{
    /// <summary>Creates an exception without details.</summary>
    public MessageFormatException()
    {
    }

    /// <summary>Creates an exception with a message.</summary>
    public MessageFormatException(string message)
        : base(message)
    {
    }

    /// <summary>Creates an exception with a message and a cause.</summary>
    public MessageFormatException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }

    /// <summary>The location in the message, or null if it is not known.</summary>
    public string? XPath { get; init; }

    /// <summary>The line in the XML, starting at 1, or null if it is not known.</summary>
    public int? LineNumber { get; init; }
}
