using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Notification.Domain;

namespace Origin.Modules.Notification.Features.CreateNotices;

/// <summary>Tells operators that an activity was paused or reopened.</summary>
internal sealed class StageNoticeHandler(OperatorNotices notices)
    : IEventHandler<ActivityPaused>, IEventHandler<ActivityReopened>
{
    public Task HandleAsync(ActivityPaused integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        notices.AddAsync(NoticeTemplates.ActivityPaused, integrationEvent.Activity, integrationEvent.IsForOneBrand,
            integrationEvent.ChangedAt, delivery.EventId, cancellationToken);

    public Task HandleAsync(ActivityReopened integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        notices.AddAsync(NoticeTemplates.ActivityReopened, integrationEvent.Activity, integrationEvent.IsForOneBrand,
            integrationEvent.ChangedAt, delivery.EventId, cancellationToken);
}
