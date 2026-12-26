using System.Runtime.CompilerServices;
using SepaKit.Camt053.Xml;

namespace SepaKit.Camt053;

/// <summary>One account statement. Its entries are read from the stream on demand.</summary>
public sealed class Statement
{
    private readonly StatementXmlReader _xml;
    private readonly int _position;
    private bool _isRead;

    internal Statement(StatementXmlReader xml, StatementXml statement)
    {
        _xml = xml;
        _position = xml.Position;
        Message = statement.MessageHeader;
        Header = statement.ReadHeader();
    }

    /// <summary>The header of the message that contains the statement.</summary>
    public MessageHeader Message { get; }

    /// <summary>The account, the balances and the other information about the statement.</summary>
    public StatementHeader Header { get; }

    /// <summary>Reads the entries one after the other. This is possible only once.</summary>
    /// <exception cref="InvalidOperationException">
    /// The entries were already read, or the reader has moved past this statement.
    /// </exception>
    public IEnumerable<StatementEntry> ReadEntries()
    {
        StartReading();
        return Iterate();

        IEnumerable<StatementEntry> Iterate()
        {
            while (Synchronous.GetResult(ReadEntryAsync(async: false, CancellationToken.None)) is { } entry)
            {
                yield return entry;
            }
        }
    }

    /// <summary>Reads the entries one after the other without blocking. This is possible only once.</summary>
    /// <exception cref="InvalidOperationException">
    /// The entries were already read, or the reader has moved past this statement.
    /// </exception>
    public IAsyncEnumerable<StatementEntry> ReadEntriesAsync(CancellationToken cancellationToken = default)
    {
        StartReading();
        return Iterate(cancellationToken);

        async IAsyncEnumerable<StatementEntry> Iterate([EnumeratorCancellation] CancellationToken token)
        {
            while (await ReadEntryAsync(async: true, token).ConfigureAwait(false) is { } entry)
            {
                yield return entry;
            }
        }
    }

    private async ValueTask<StatementEntry?> ReadEntryAsync(bool async, CancellationToken cancellationToken)
    {
        EnsureCurrent();
        var entry = await _xml.ReadEntryAsync(async, cancellationToken).ConfigureAwait(false);
        return entry?.Read(Header.Account);
    }

    private void StartReading()
    {
        if (_isRead)
        {
            throw new InvalidOperationException(
                "The entries can be read only once, because they are not kept in memory. Store them if you need them again.");
        }

        EnsureCurrent();
        _isRead = true;
    }

    private void EnsureCurrent()
    {
        if (_xml.Position != _position)
        {
            throw new InvalidOperationException(
                "The reader has moved past this statement. Read the entries inside the loop over the statements, not after it.");
        }
    }
}
