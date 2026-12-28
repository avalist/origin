namespace Origin.BuildingBlocks.Outbox;

/// <summary>
/// Handles an event in the worker, at least once. Change tracked entities of the registered context and leave them
/// unsaved: they are saved together with a receipt, so the database changes once however often the event arrives.
/// Save earlier only what must survive a failure, such as a note that an external call has started.
/// </summary>
public interface IEventHandler<in TEvent> where TEvent : IIntegrationEvent
{
    /// <param name="integrationEvent">What happened.</param>
    /// <param name="delivery">This attempt to handle it.</param>
    /// <param name="cancellationToken">Ends at the time limit. A handler that ignores it keeps its slot.</param>
    Task HandleAsync(TEvent integrationEvent, EventDelivery delivery, CancellationToken cancellationToken);
}

/// <summary>One attempt to handle an event.</summary>
public sealed class EventDelivery
{
    private readonly Func<CancellationToken, Task<bool>> _holdsLease;

    internal EventDelivery(Guid eventId, int attempt, Func<CancellationToken, Task<bool>> holdsLease)
    {
        EventId = eventId;
        Attempt = attempt;
        _holdsLease = holdsLease;
    }

    public Guid EventId { get; }

    /// <summary>One for the first attempt.</summary>
    public int Attempt { get; }

    /// <summary>
    /// Call this just before every external call. A worker that was frozen may find that another one has taken
    /// over, and would otherwise repeat the call.
    /// </summary>
    public async Task EnsureLeaseAsync(CancellationToken cancellationToken)
    {
        if (!await _holdsLease(cancellationToken))
            throw new LeaseLostException();
    }
}

/// <summary>A failure that the handler can name. The code is stored and shown, so it must be a fixed label.</summary>
public sealed class EventFailedException : Exception
{
    public EventFailedException(string code, bool permanent = false)
        : base($"The event was not handled: {code}.")
    {
        ArgumentException.ThrowIfNullOrEmpty(code);
        if (code.Length > 64 || !code.All(character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '_'))
            throw new ArgumentException("Use lowercase letters, digits and underscores.", nameof(code));

        Code = code;
        Permanent = permanent;
    }

    public string Code { get; }

    /// <summary>Whether trying again cannot help.</summary>
    public bool Permanent { get; }
}

/// <summary>Another worker holds the item now, so this attempt ends without a result.</summary>
public sealed class LeaseLostException : Exception
{
    internal LeaseLostException() : base("Another worker holds this item.")
    {
    }
}
