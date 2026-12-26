using System.Xml;
using SepaKit.Shared;

namespace SepaKit;

/// <summary>Finds out which ISO 20022 message a file contains.</summary>
public static class MessageVersionDetector
{
    /// <summary>Reads the name and version of a message from the XML namespace of its root element.</summary>
    /// <param name="stream">
    /// The XML document. It must support seeking. Only its start is read, and then its position is restored.
    /// </param>
    /// <returns>
    /// The name, for example <c>pain.001.001.09</c>, or null if the stream does not contain an ISO 20022
    /// message. The name can be one that this library does not support.
    /// </returns>
    /// <exception cref="ArgumentException">The stream does not support seeking.</exception>
    public static string? Detect(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanSeek)
        {
            throw new ArgumentException("The stream must support seeking, because its position is restored.", nameof(stream));
        }

        var start = stream.Position;
        try
        {
            using var reader = XmlReader.Create(
                stream,
                new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            return reader.MoveToContent() == XmlNodeType.Element ? GetMessageName(reader) : null;
        }
        catch (XmlException)
        {
            return null;
        }
        finally
        {
            stream.Position = start;
        }
    }

    private static string? GetMessageName(XmlReader root)
    {
        var hasName = root.LocalName == "Document"
            && root.NamespaceURI.StartsWith(MessageNamespace.Prefix, StringComparison.Ordinal)
            && root.NamespaceURI.Length > MessageNamespace.Prefix.Length;
        return hasName ? root.NamespaceURI[MessageNamespace.Prefix.Length..] : null;
    }
}
