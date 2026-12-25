namespace SepaKit.Pain001;

/// <summary>Creates a SEPA credit transfer message step by step and calculates its totals.</summary>
/// <remarks>
/// The builder only makes sure that the message is complete. Use <see cref="Pain001Validator"/> to
/// check the rules, for example the allowed characters.
/// </remarks>
public sealed class Pain001Builder
{
    private readonly string _messageId;
    private readonly TimeProvider _timeProvider;
    private readonly List<PaymentBatch> _batches = [];
    private Party? _initiatingParty;

    private Pain001Builder(string messageId, TimeProvider timeProvider)
    {
        _messageId = messageId;
        _timeProvider = timeProvider;
    }

    /// <summary>Starts a message.</summary>
    /// <param name="messageId">An identification that you have not used before with this bank.</param>
    /// <param name="timeProvider">The clock for the creation time, or null for the system clock.</param>
    public static Pain001Builder Create(string messageId, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(messageId);

        return new Pain001Builder(messageId, timeProvider ?? TimeProvider.System);
    }

    /// <summary>Sets the name of the party that sends the message.</summary>
    public Pain001Builder InitiatingParty(string name) => InitiatingParty(new Party { Name = name });

    /// <summary>Sets the party that sends the message.</summary>
    public Pain001Builder InitiatingParty(Party party)
    {
        ArgumentNullException.ThrowIfNull(party);

        _initiatingParty = party;
        return this;
    }

    /// <summary>Adds transfers from one account on one day.</summary>
    /// <param name="batchId">An identification that is unique in the message.</param>
    /// <param name="configure">Sets the debtor, the date and the transfers.</param>
    /// <exception cref="InvalidOperationException">The debtor, the date or the transfers are missing.</exception>
    public Pain001Builder AddBatch(string batchId, Action<PaymentBatchBuilder> configure)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(batchId);
        ArgumentNullException.ThrowIfNull(configure);

        var builder = new PaymentBatchBuilder(batchId);
        configure(builder);
        _batches.Add(builder.Build());
        return this;
    }

    /// <summary>Creates the message.</summary>
    /// <exception cref="InvalidOperationException">The initiating party or the batches are missing.</exception>
    public Pain001Message Build()
    {
        if (_batches.Count == 0)
        {
            throw new InvalidOperationException("The message has no batches. Call AddBatch.");
        }

        var now = _timeProvider.GetLocalNow();
        return new Pain001Message
        {
            MessageId = _messageId,
            CreatedAt = IsoDateTime.From(now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond))),
            DeclaredTransactionCount = _batches.Sum(batch => (long)batch.Transfers.Count),
            DeclaredControlSum = _batches.Sum(batch => batch.DeclaredControlSum),
            InitiatingParty = _initiatingParty
                ?? throw new InvalidOperationException("The message has no initiating party. Call InitiatingParty."),
            Batches = [.. _batches],
        };
    }
}
