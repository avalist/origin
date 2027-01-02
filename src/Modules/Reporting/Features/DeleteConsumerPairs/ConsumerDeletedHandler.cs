using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Outbox;
using Origin.Modules.Reporting.Infrastructure.Persistence;

namespace Origin.Modules.Reporting.Features.DeleteConsumerPairs;

/// <summary>Forgets with which brands a deleted account engaged. Totals hold no account, so they stay.</summary>
internal sealed class ConsumerDeletedHandler(ReportingDbContext context) : IEventHandler<ConsumerDeleted>
{
    // Saved before the receipt, which is safe because repeating it finds nothing.
    public Task HandleAsync(ConsumerDeleted integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        context.Database.ExecuteSqlAsync(
            $"DELETE FROM reporting.pairs WHERE account_id = {integrationEvent.AggregateId}", cancellationToken);
}
