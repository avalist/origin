using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Notification.Domain;

namespace Origin.Modules.Notification.Features.CreateNotices;

/// <summary>Tells operators that a brand or a channel waits for a decision. Only the notice's link says which brand.</summary>
internal sealed class ReviewNoticeHandler(OperatorNotices notices)
    : IEventHandler<VerificationSubmitted>, IEventHandler<ChannelSubmitted>
{
    public Task HandleAsync(VerificationSubmitted integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(NoticeTemplates.VerificationSubmitted, integrationEvent.BrandId, integrationEvent.SubmittedAt, delivery,
            cancellationToken);

    public Task HandleAsync(ChannelSubmitted integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(NoticeTemplates.ChannelSubmitted, integrationEvent.BrandId, integrationEvent.SubmittedAt, delivery,
            cancellationToken);

    private Task AddAsync(
        string template, Guid brandId, DateTimeOffset submittedAt, EventDelivery delivery, CancellationToken cancellationToken) =>
        notices.AddAsync(template, Activity.BrandOnboarding.Code, isForOneBrand: true, submittedAt, delivery.EventId,
            cancellationToken, brandId);
}
