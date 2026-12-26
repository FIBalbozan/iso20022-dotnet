using System.Runtime.CompilerServices;
using SepaKit.Camt053.Xml;

namespace SepaKit.Camt053;

/// <summary>Reads statements from XML as a stream, so that large files do not have to fit into memory.</summary>
/// <remarks>
/// <para>
/// Only one entry is in memory at a time. Read the entries inside the loop over the statements: methods like
/// <c>ToList</c> and <c>Single</c> move past the statement, and then its entries are gone.
/// The reader is not thread-safe.
/// </para>
/// <para>
/// Versions 02 and 08 (<c>camt.053.001.02</c> and <c>camt.053.001.08</c>) are supported. The version is
/// detected from the XML namespace. The reader does not check whether the content makes
/// sense; use <see cref="Camt053Validator"/> for that. Elements that are not part of the model are ignored.
/// </para>
/// <para>
/// All reading methods throw a <see cref="MessageFormatException"/> if the text is not a supported camt.053
/// message, a required element is missing, or a value has the wrong format.
/// </para>
/// </remarks>
public sealed class Camt053Reader : IDisposable
{
    private readonly StatementXmlReader _xml;

    private Camt053Reader(StatementXmlReader xml) => _xml = xml;

    /// <summary>Creates a reader. Nothing is read yet, and the stream is never closed.</summary>
    public static Camt053Reader Create(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        return new Camt053Reader(new StatementXmlReader(stream));
    }

    /// <summary>Reads the statements one after the other.</summary>
    public IEnumerable<Statement> ReadStatements()
    {
        while (Synchronous.GetResult(_xml.ReadStatementAsync(async: false, CancellationToken.None)) is { } statement)
        {
            yield return new Statement(_xml, statement);
        }
    }

    /// <summary>Reads the statements one after the other without blocking.</summary>
    public async IAsyncEnumerable<Statement> ReadStatementsAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        while (await _xml.ReadStatementAsync(async: true, cancellationToken).ConfigureAwait(false) is { } statement)
        {
            yield return new Statement(_xml, statement);
        }
    }

    /// <summary>Releases the resources of the reader, but does not close the stream.</summary>
    public void Dispose() => _xml.Dispose();
}
