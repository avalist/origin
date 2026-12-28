namespace Origin.BuildingBlocks.Outbox;

/// <summary>
/// Something that happened in one module and is handled in the background, possibly by other modules. It is stored
/// as JSON, so it must not hold secrets or personal data.
/// </summary>
public interface IIntegrationEvent
{
    /// <summary>A stable name with a version, such as <c>operations.activity_paused.v1</c>.</summary>
    static abstract string EventType { get; }

    Guid AggregateId { get; }

    /// <summary>
    /// Raised by each change of the aggregate. Events can arrive in any order, so a handler that keeps state
    /// ignores an event that is older than the state it holds.
    /// </summary>
    int AggregateVersion { get; }
}
