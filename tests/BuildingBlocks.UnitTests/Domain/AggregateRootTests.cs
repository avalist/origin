using Origin.BuildingBlocks.Domain;

namespace Origin.BuildingBlocks.UnitTests.Domain;

public sealed class AggregateRootTests
{
    [Fact]
    public void PopReturnsEventsInOrderAndClearsThem()
    {
        var aggregate = new Sample();
        aggregate.AddDomainEvent(new Happened(1));
        aggregate.AddDomainEvent(new Happened(2));

        var events = aggregate.PopDomainEvents();

        Assert.Equal([new Happened(1), new Happened(2)], events);
        Assert.Empty(aggregate.PopDomainEvents());
        Assert.Equal(2, events.Count);
    }

    private sealed class Sample : AggregateRoot<Guid>;

    private sealed record Happened(int Order) : IDomainEvent;
}
