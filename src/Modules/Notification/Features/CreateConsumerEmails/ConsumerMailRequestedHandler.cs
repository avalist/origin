using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Notification.Domain;
using Origin.Modules.Notification.Features.SendEmail;
using Origin.Modules.Notification.Infrastructure.Email;
using Origin.Modules.Notification.Infrastructure.Persistence;

namespace Origin.Modules.Notification.Features.CreateConsumerEmails;

/// <summary>Adds the email to a consumer, to be sent as separate work.</summary>
internal sealed class ConsumerMailRequestedHandler(
    NotificationDbContext context, EmailProvider email, RecoverySettings recovery, TimeProvider time)
    : IEventHandler<ConsumerMailRequested>
{
    public Task HandleAsync(ConsumerMailRequested integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        var request = new NoticeEmail
        {
            Id = Guid.CreateVersion7(),
            ConsumerMailId = integrationEvent.AggregateId,
            SkippedAt = email.IsOn ? null : time.GetUtcNow()
        };
        context.Add(request);
        if (email.IsOn)
            context.AppendEvent(new EmailRequested(request.Id), recovery, time);

        return Task.CompletedTask;
    }
}
