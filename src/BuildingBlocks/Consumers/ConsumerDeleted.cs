using Origin.BuildingBlocks.Outbox;

namespace Origin.BuildingBlocks.Consumers;

/// <summary>
/// A consumer deleted their account. Every module that stores something about consumers handles this and deletes it.
/// </summary>
/// <param name="AggregateId">The ID of the account.</param>
public sealed record ConsumerDeleted(Guid AggregateId) : IIntegrationEvent
{
    public static string EventType => "identity.consumer_deleted.v1";

    public int AggregateVersion => 1;
}
