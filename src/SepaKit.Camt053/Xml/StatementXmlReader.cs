using System.Xml;
using System.Xml.Linq;
using SepaKit.Shared;

namespace SepaKit.Camt053.Xml;

/// <summary>Moves forward through a message and loads one small part at a time.</summary>
/// <remarks>
/// The methods have a parameter that selects synchronous or asynchronous reading, so that the logic
/// exists only once. With <c>async: false</c> the returned task is always completed.
/// </remarks>
internal sealed class StatementXmlReader : IDisposable
{
    private const string RootPath = "/Document";
    private const string MessageElement = "BkToCstmrStmt";
    private const string MessagePath = RootPath + "/" + MessageElement;
    private const string EntryElement = "Ntry";

    // Depths of the elements in the document.
    private const int MessageDepth = 1;
    private const int StatementDepth = 2;
    private const int StatementContentDepth = 3;

    private readonly XmlReader _reader;
    private MessageHeader? _messageHeader;
    private int _statementCount;
    private int _entryCount;
    private bool _isAtEntry;
    private bool _isInStatement;

    public StatementXmlReader(Stream stream) =>
        _reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            Async = true,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreProcessingInstructions = true,
        });

    /// <summary>
    /// Changes whenever the reader leaves a statement, also after the last one. Entries can be read only
    /// while it has the same value as when their statement was read.
    /// </summary>
    public int Position { get; private set; }

    /// <summary>Moves to the next statement and reads everything before its entries, or returns null at the end.</summary>
    public async ValueTask<StatementXml?> ReadStatementAsync(bool async, CancellationToken cancellationToken)
    {
        _messageHeader ??= await ReadMessageHeaderAsync(async, cancellationToken).ConfigureAwait(false);

        Position++;
        _isAtEntry = false;
        _isInStatement = false;
        do
        {
            if (!await MoveToChildAsync(StatementDepth, async).ConfigureAwait(false))
            {
                return null;
            }
        }
        while (_reader.LocalName != "Stmt");

        _statementCount++;
        _entryCount = 0;
        var path = XPathSteps.Append(MessagePath, "Stmt", _statementCount);
        var lineNumber = ((IXmlLineInfo)_reader).LineNumber;
        var content = new XElement(XName.Get(_reader.LocalName, _reader.NamespaceURI));

        _isInStatement = !_reader.IsEmptyElement;
        while (_isInStatement && await MoveToContentAsync(async).ConfigureAwait(false))
        {
            if (_reader.LocalName == EntryElement)
            {
                _isAtEntry = true;
                break;
            }

            content.Add(await LoadAsync(async, cancellationToken).ConfigureAwait(false));
        }

        return new StatementXml(_messageHeader, content, path, lineNumber);
    }

    /// <summary>Loads the next entry of the current statement, or returns null after the last one.</summary>
    public async ValueTask<EntryXml?> ReadEntryAsync(bool async, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        while (_isInStatement && (_isAtEntry || await MoveToContentAsync(async).ConfigureAwait(false)))
        {
            _isAtEntry = false;
            if (_reader.LocalName == EntryElement)
            {
                _entryCount++;
                var parentPath = XPathSteps.Append(MessagePath, "Stmt", _statementCount);
                return new EntryXml(
                    await LoadAsync(async, cancellationToken).ConfigureAwait(false),
                    XPathSteps.Append(parentPath, EntryElement, _entryCount));
            }
        }

        return null;
    }

    public void Dispose() => _reader.Dispose();

    private async ValueTask<MessageHeader> ReadMessageHeaderAsync(bool async, CancellationToken cancellationToken)
    {
        while (_reader.NodeType != XmlNodeType.Element && await ReadNodeAsync(async).ConfigureAwait(false))
        {
        }

        if (_reader.LocalName != "Document" || !Schemas.IsSupported(_reader.NamespaceURI))
        {
            throw CreateException(
                $"The root element '{_reader.LocalName}' in the namespace '{_reader.NamespaceURI}' is not a supported camt.053 message.",
                "/" + _reader.LocalName);
        }

        if (_reader.IsEmptyElement
            || !await MoveToChildAsync(MessageDepth, async).ConfigureAwait(false)
            || _reader.LocalName != MessageElement)
        {
            throw CreateException($"The element '{MessageElement}' is missing.", RootPath);
        }

        if (_reader.IsEmptyElement
            || !await MoveToChildAsync(StatementDepth, async).ConfigureAwait(false)
            || _reader.LocalName != "GrpHdr")
        {
            throw CreateException("The element 'GrpHdr' is missing.", MessagePath);
        }

        var header = await LoadAsync(async, cancellationToken).ConfigureAwait(false);
        return StatementMapper.ReadMessageHeader(new ElementReader(header, MessagePath + "/GrpHdr"));
    }

    private async ValueTask<bool> MoveToContentAsync(bool async) =>
        _isInStatement = await MoveToChildAsync(StatementContentDepth, async).ConfigureAwait(false);

    /// <summary>Moves to the next element at this depth. Returns false at the end of the parent.</summary>
    private async ValueTask<bool> MoveToChildAsync(int depth, bool async)
    {
        while (await ReadNodeAsync(async).ConfigureAwait(false))
        {
            if (_reader.NodeType == XmlNodeType.Element && _reader.Depth == depth)
            {
                return true;
            }

            if (_reader.NodeType == XmlNodeType.EndElement && _reader.Depth == depth - 1)
            {
                return false;
            }
        }

        return false;
    }

    private async ValueTask<bool> ReadNodeAsync(bool async)
    {
        try
        {
            return async ? await _reader.ReadAsync().ConfigureAwait(false) : _reader.Read();
        }
        catch (XmlException exception)
        {
            throw CreateException(exception);
        }
    }

    /// <summary>Loads the current element. Afterwards the reader is at its end.</summary>
    private async ValueTask<XElement> LoadAsync(bool async, CancellationToken cancellationToken)
    {
        const LoadOptions Options = LoadOptions.SetLineInfo | LoadOptions.PreserveWhitespace;
        try
        {
            using var subtree = _reader.ReadSubtree();
            return async
                ? await XElement.LoadAsync(subtree, Options, cancellationToken).ConfigureAwait(false)
                : XElement.Load(subtree, Options);
        }
        catch (XmlException exception)
        {
            throw CreateException(exception);
        }
    }

    private MessageFormatException CreateException(string message, string xpath) => new(message)
    {
        XPath = xpath,
        LineNumber = ((IXmlLineInfo)_reader).LineNumber,
    };

    private static MessageFormatException CreateException(XmlException exception) =>
        new("The text is not well-formed XML: " + exception.Message, exception)
        {
            LineNumber = exception.LineNumber == 0 ? null : exception.LineNumber,
        };
}
