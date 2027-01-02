using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Outbox;
using Origin.Modules.Engagement.Infrastructure.Persistence;

namespace Origin.Modules.Engagement.Features.DeleteConsumerSaves;

/// <summary>Forgets what a deleted account saved and followed.</summary>
internal sealed class ConsumerDeletedHandler(EngagementDbContext context) : IEventHandler<ConsumerDeleted>
{
    // One statement, saved before the receipt, which is safe because repeating it finds nothing.
    public Task HandleAsync(ConsumerDeleted integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        context.Database.ExecuteSqlAsync($"""
            WITH favorites AS (DELETE FROM engagement.favorites WHERE consumer_id = {integrationEvent.AggregateId})
            DELETE FROM engagement.follows WHERE consumer_id = {integrationEvent.AggregateId}
            """, cancellationToken);
}
