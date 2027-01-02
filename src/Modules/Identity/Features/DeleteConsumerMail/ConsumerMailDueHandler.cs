using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Outbox;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.DeleteConsumerMail;

/// <summary>An address was kept for as long as it may be. Delivered a day after a code was made.</summary>
internal sealed record ConsumerMailDue(Guid AggregateId) : IIntegrationEvent
{
    public static string EventType => "identity.consumer_mail_due.v1";

    public int AggregateVersion => 1;
}

internal sealed class ConsumerMailDueHandler(IdentityDbContext context) : IEventHandler<ConsumerMailDue>
{
    public async Task HandleAsync(ConsumerMailDue integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        if (await context.ConsumerCodes.SingleOrDefaultAsync(row => row.Id == integrationEvent.AggregateId, cancellationToken)
            is { } code)
            context.Remove(code);
    }
}
