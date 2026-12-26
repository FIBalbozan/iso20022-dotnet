using System.Xml.Linq;
using SepaKit.Shared;

namespace SepaKit.Camt053.Xml;

/// <summary>The part of a statement before its entries.</summary>
/// <param name="MessageHeader">The header of the message.</param>
/// <param name="Element">A <c>Stmt</c> element without its entries.</param>
/// <param name="Path">The path of the statement in the document.</param>
/// <param name="LineNumber">The line of the statement.</param>
internal sealed record StatementXml(MessageHeader MessageHeader, XElement Element, string Path, int LineNumber)
{
    public StatementHeader ReadHeader()
    {
        try
        {
            return StatementMapper.ReadStatementHeader(new ElementReader(Element, Path));
        }
        catch (MessageFormatException exception) when (exception.LineNumber is null)
        {
            // The Stmt element itself was created while reading, so it has no line number.
            throw new MessageFormatException(exception.Message, exception) { XPath = exception.XPath, LineNumber = LineNumber };
        }
    }
}
