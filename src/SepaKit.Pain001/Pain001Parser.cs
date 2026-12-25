using SepaKit.Pain001.Xml;

namespace SepaKit.Pain001;

/// <summary>Reads messages from XML.</summary>
public static class Pain001Parser
{
    /// <summary>Reads a message. The version is detected from the XML namespace. The stream is left open.</summary>
    /// <remarks>
    /// <para>
    /// The parser does not check whether the content makes sense: a message with a wrong total or an
    /// invalid IBAN can be read. Use <see cref="Pain001Validator"/> to check it.
    /// </para>
    /// <para>
    /// Elements that SEPA credit transfers do not use are ignored. The validator reports them.
    /// </para>
    /// </remarks>
    /// <exception cref="MessageFormatException">
    /// The text is not a pain.001 message of a supported version, a required element is missing, or a
    /// value has the wrong format.
    /// </exception>
    public static Pain001Message Parse(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        return MessageReader.Read(MessageReader.Load(stream), []);
    }
}
