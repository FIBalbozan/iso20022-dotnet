using System.Xml.Linq;
using SepaKit.Shared;

namespace SepaKit.Camt053.Xml;

/// <summary>One entry of a statement.</summary>
/// <param name="Element">The <c>Ntry</c> element.</param>
/// <param name="Path">The path of the entry in the document.</param>
internal sealed record EntryXml(XElement Element, string Path)
{
    public StatementEntry Read(AccountId statementAccount) =>
        StatementMapper.ReadEntry(new ElementReader(Element, Path), statementAccount);
}
