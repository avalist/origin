namespace Origin.BuildingBlocks.Domain;

public interface IAggregateRoot
{
    void AddDomainEvent(IDomainEvent domainEvent);

    /// <summary>Returns the pending events in the order they were raised and clears them.</summary>
    IReadOnlyList<IDomainEvent> PopDomainEvents();
}
