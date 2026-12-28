using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Notification.Domain;
using Origin.Modules.Notification.Features.SendEmail;
using Origin.Modules.Notification.Infrastructure.Email;
using Origin.Modules.Notification.Infrastructure.Persistence;

namespace Origin.Modules.Notification.Features.CreateNotices;

/// <summary>
/// Adds a notice for every active operator and, while email is on, an email that is sent as separate work. A failed
/// email therefore cannot affect the notices or the emails of others.
/// </summary>
internal sealed class StageNoticeHandler(
    NotificationDbContext context, IOperatorDirectory operators, NoticeTemplates templates, EmailProvider email,
    RecoverySettings recovery, TimeProvider time)
    : IEventHandler<ActivityPaused>, IEventHandler<ActivityReopened>
{
    public Task HandleAsync(ActivityPaused integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(NoticeTemplates.ActivityPaused, integrationEvent.Activity, integrationEvent.IsForOneBrand,
            integrationEvent.ChangedAt, delivery.EventId, cancellationToken);

    public Task HandleAsync(ActivityReopened integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(NoticeTemplates.ActivityReopened, integrationEvent.Activity, integrationEvent.IsForOneBrand,
            integrationEvent.ChangedAt, delivery.EventId, cancellationToken);

    private async Task AddAsync(
        string template, string activity, bool isForOneBrand, DateTimeOffset changedAt, Guid eventId,
        CancellationToken cancellationToken)
    {
        var version = templates.Latest(template);
        foreach (var accountId in await operators.ListActiveAsync(cancellationToken))
        {
            var notice = new Notice
            {
                Id = Guid.CreateVersion7(),
                EventId = eventId,
                AccountId = accountId,
                TemplateKey = template,
                TemplateVersion = version,
                Activity = activity,
                IsForOneBrand = isForOneBrand,
                OccurredAt = changedAt
            };
            context.Add(notice);
            if (!email.IsOn)
                continue;

            var request = new NoticeEmail { Id = Guid.CreateVersion7(), NoticeId = notice.Id };
            context.Add(request);
            context.AppendEvent(new EmailRequested(request.Id), recovery, time);
        }
    }
}
