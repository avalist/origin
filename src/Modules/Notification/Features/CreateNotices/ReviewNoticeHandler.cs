using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Notification.Domain;

namespace Origin.Modules.Notification.Features.CreateNotices;

/// <summary>
/// Tells operators that a brand, a channel, a product or a campaign waits for a decision, or that a campaign needs another
/// approval. Only the notice's link says which.
/// </summary>
internal sealed class ReviewNoticeHandler(OperatorNotices notices)
    : IEventHandler<VerificationSubmitted>, IEventHandler<ChannelSubmitted>, IEventHandler<ListingSubmitted>,
        IEventHandler<CampaignSubmitted>, IEventHandler<CampaignOutdated>
{
    public Task HandleAsync(VerificationSubmitted integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(Activity.BrandOnboarding, NoticeTemplates.VerificationSubmitted, integrationEvent.BrandId,
            integrationEvent.SubmittedAt, delivery, cancellationToken);

    public Task HandleAsync(ChannelSubmitted integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(Activity.BrandOnboarding, NoticeTemplates.ChannelSubmitted, integrationEvent.BrandId,
            integrationEvent.SubmittedAt, delivery, cancellationToken);

    public Task HandleAsync(ListingSubmitted integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(Activity.BrandOnboarding, NoticeTemplates.ListingSubmitted, integrationEvent.BrandId,
            integrationEvent.SubmittedAt, delivery, cancellationToken, integrationEvent.ProductId);

    public Task HandleAsync(CampaignSubmitted integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(Activity.Campaigns, NoticeTemplates.CampaignSubmitted, integrationEvent.BrandId, integrationEvent.SubmittedAt,
            delivery, cancellationToken);

    public Task HandleAsync(CampaignOutdated integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(Activity.Campaigns, NoticeTemplates.CampaignOutdated, integrationEvent.BrandId, integrationEvent.OutdatedAt,
            delivery, cancellationToken);

    private Task AddAsync(Activity activity, string template, Guid brandId, DateTimeOffset submittedAt, EventDelivery delivery,
        CancellationToken cancellationToken, Guid? productId = null) =>
        notices.AddAsync(template, activity.Code, isForOneBrand: true, submittedAt, delivery.EventId,
            cancellationToken, brandId, productId);
}
