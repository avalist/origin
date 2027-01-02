using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Outbox;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.DeleteConsumerMail;

/// <summary>An address was kept for as long as it may be. Delivered a day after a code or notice was made.</summary>
internal sealed record ConsumerMailDue(Guid AggregateId) : IIntegrationEvent
{
    public static string EventType => "identity.consumer_mail_due.v1";

    public int AggregateVersion => 1;
}

internal sealed class ConsumerMailDueHandler(IdentityDbContext context) : IEventHandler<ConsumerMailDue>
{
    public async Task HandleAsync(ConsumerMailDue integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        // Saved before the receipt, which is safe because repeating it finds nothing. The row can also be gone already.
        await context.ConsumerCodes.Where(row => row.Id == integrationEvent.AggregateId).ExecuteDeleteAsync(cancellationToken);
        await context.ConsumerCodeCounts.Where(row => row.Id == integrationEvent.AggregateId).ExecuteDeleteAsync(cancellationToken);
        await context.ConsumerNotices.Where(row => row.Id == integrationEvent.AggregateId).ExecuteDeleteAsync(cancellationToken);
    }
}
