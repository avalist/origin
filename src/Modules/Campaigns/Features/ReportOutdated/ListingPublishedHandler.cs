using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.ReportOutdated;

/// <summary>
/// Reports each approved campaign that a new version of a product hides. It changes no campaign, so an event that is late
/// or lost never shows or hides one.
/// </summary>
internal sealed class ListingPublishedHandler(
    CampaignsDbContext context, IPublishedProducts products, RecoverySettings recovery, TimeProvider time)
    : IEventHandler<ListingPublished>
{
    public async Task HandleAsync(
        ListingPublished integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        var (brandId, productId, revisionId) =
            (integrationEvent.BrandId, integrationEvent.ProductId, integrationEvent.AggregateId);
        var campaigns = await context.ListNotOverAsync(brandId, productId, time.GetUtcNow(), cancellationToken);
        if (campaigns.Count == 0)
            return;

        // A later version has its own event, and an operator can have approved it already. Nothing is found while the product
        // or the brand is hidden.
        var published = await products.FindAsync(brandId, [productId], cancellationToken);
        if (published.Any(row => row.RevisionId != revisionId))
            return;

        foreach (var campaign in campaigns.Where(row => row.IsOutdatedBy(productId, revisionId)))
        {
            context.AppendEvent(
                new CampaignOutdated(campaign.Id, campaign.Version, brandId, integrationEvent.PublishedAt), recovery, time);
        }
    }
}
