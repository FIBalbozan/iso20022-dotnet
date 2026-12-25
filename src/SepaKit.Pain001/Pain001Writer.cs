using System.Text;
using System.Xml;
using SepaKit.Pain001.Xml;

namespace SepaKit.Pain001;

/// <summary>Writes messages as XML.</summary>
public static class Pain001Writer
{
    /// <summary>Writes a message as indented UTF-8 XML. The stream is left open.</summary>
    /// <remarks>
    /// The message is written as it is. Use <see cref="Pain001Validator"/> to find out whether it is valid.
    /// </remarks>
    /// <exception cref="ArgumentException">A text contains a character that is not allowed in XML.</exception>
    public static void Write(Pain001Message message, Stream stream, Pain001Version version)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(stream);

        var settings = new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            Indent = true,
            NewLineChars = "\n",

            // Keeps line breaks in texts. The default would change them.
            NewLineHandling = NewLineHandling.Entitize,
        };
        using var writer = XmlWriter.Create(stream, settings);
        new MessageWriter(writer, Schemas.GetNamespace(version)).Write(message);
    }
}
