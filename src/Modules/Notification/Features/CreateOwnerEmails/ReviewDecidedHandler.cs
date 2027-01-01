using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Notification.Domain;
using Origin.Modules.Notification.Features.SendEmail;
using Origin.Modules.Notification.Infrastructure.Email;
using Origin.Modules.Notification.Infrastructure.Persistence;

namespace Origin.Modules.Notification.Features.CreateOwnerEmails;

/// <summary>
/// Adds an email that tells the owner of a brand about a result, an action of an operator or the brand's inactivity, to be
/// sent as separate work. While email is off nothing is kept, because the portal shows it.
/// </summary>
internal sealed class ReviewDecidedHandler(
    NotificationDbContext context, EmailProvider email, RecoverySettings recovery, TimeProvider time)
    : IEventHandler<VerificationDecided>, IEventHandler<ChannelDecided>, IEventHandler<ListingDecided>,
        IEventHandler<CampaignDecided>, IEventHandler<EnforcementChanged>, IEventHandler<BrandInactive>
{
    public Task HandleAsync(VerificationDecided integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(OwnerTemplates.VerificationResult, integrationEvent.BrandId, delivery.EventId);

    public Task HandleAsync(ChannelDecided integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(OwnerTemplates.ChannelResult, integrationEvent.BrandId, delivery.EventId);

    public Task HandleAsync(ListingDecided integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(OwnerTemplates.ListingResult, integrationEvent.BrandId, delivery.EventId);

    public Task HandleAsync(CampaignDecided integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(OwnerTemplates.CampaignResult, integrationEvent.BrandId, delivery.EventId);

    public Task HandleAsync(EnforcementChanged integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(OwnerTemplates.EnforcementNews, integrationEvent.BrandId, delivery.EventId);

    public Task HandleAsync(BrandInactive integrationEvent, EventDelivery delivery, CancellationToken cancellationToken) =>
        AddAsync(OwnerTemplates.InactivityNews, integrationEvent.AggregateId, delivery.EventId);

    private Task AddAsync(string template, Guid brandId, Guid eventId)
    {
        if (!email.IsOn)
            return Task.CompletedTask;

        var request = new NoticeEmail
        {
            Id = Guid.CreateVersion7(),
            OwnerBrandId = brandId,
            OwnerTemplate = template,
            SourceEventId = eventId
        };
        context.Add(request);
        context.AppendEvent(new EmailRequested(request.Id), recovery, time);
        return Task.CompletedTask;
    }
}
