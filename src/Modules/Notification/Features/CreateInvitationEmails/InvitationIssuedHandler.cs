using Origin.BuildingBlocks.Invitations;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Notification.Domain;
using Origin.Modules.Notification.Features.SendEmail;
using Origin.Modules.Notification.Infrastructure.Email;
using Origin.Modules.Notification.Infrastructure.Persistence;

namespace Origin.Modules.Notification.Features.CreateInvitationEmails;

/// <summary>Adds the email for one issue of an invitation, to be sent as separate work.</summary>
internal sealed class InvitationIssuedHandler(
    NotificationDbContext context, EmailProvider email, RecoverySettings recovery, TimeProvider time)
    : IEventHandler<InvitationIssued>
{
    public Task HandleAsync(InvitationIssued integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        var request = new NoticeEmail
        {
            Id = Guid.CreateVersion7(),
            InvitationId = integrationEvent.AggregateId,
            IssueNumber = integrationEvent.AggregateVersion,
            // Kept, so that the status can say that email is off.
            SkippedAt = email.IsOn ? null : time.GetUtcNow()
        };
        context.Add(request);
        if (email.IsOn)
            context.AppendEvent(new EmailRequested(request.Id), recovery, time);

        return Task.CompletedTask;
    }
}
