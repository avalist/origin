using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.Shared;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.PublicCampaigns;

/// <summary>The campaigns for one opening of the home page. Each answer picks again.</summary>
internal sealed record GetPublicCampaignsQuery : IQuery<Result<PublicCampaignsResponse>>;

/// <summary>
/// <c>Launches</c> has at most one for each of the last seven days, latest first. <c>Featured</c> has at most one product
/// for each main taste. <c>Spotlight</c> and <c>Season</c> are null if none can be shown.
/// </summary>
internal sealed record PublicCampaignsResponse(
    IReadOnlyList<PublicLaunch> Launches, IReadOnlyList<PublicCampaignProduct> Featured, PublicSpotlight? Spotlight,
    PublicSeason? Season);

/// <summary><c>FirstDay</c> is the day in Bangkok on which the launch started.</summary>
internal sealed record PublicLaunch(DateOnly FirstDay, PublicCampaignProduct Product);

/// <summary><c>Slug</c> is the address of the shop, and <c>PrimaryTaste</c> the code of the main taste.</summary>
internal sealed record PublicCampaignProduct(Guid Id, Guid BrandId, string Slug, string BrandName, string Title,
    string Category, string PrimaryTaste, string? Notes, Guid CoverImageId);

/// <summary>
/// <c>Text</c> is plain text. <c>ImageAlt</c> is empty if the image has no description. <c>Products</c> has one or two, in
/// the order that the owner chose.
/// </summary>
internal sealed record PublicSpotlight(
    PublicSpotlightBrand Brand, Guid ImageId, string ImageAlt, string Text, IReadOnlyList<PublicCampaignProduct> Products);

/// <summary>
/// The season that runs now. <c>LastDay</c> is a day in Bangkok. <c>Products</c> has every product that can be shown, at
/// least one, in a new random order.
/// </summary>
internal sealed record PublicSeason(
    string Name, string Text, DateOnly LastDay, IReadOnlyList<PublicCampaignProduct> Products);

internal sealed record PublicSpotlightBrand(string Slug, string Name, string Province);

internal sealed class GetPublicCampaignsHandler(CampaignsDbContext context, ShownParts parts, IDiscoverableBrands brands,
    IActivityGate gate, TimeProvider time) : IQueryHandler<GetPublicCampaignsQuery, Result<PublicCampaignsResponse>>
{
    public async Task<Result<PublicCampaignsResponse>> Handle(
        GetPublicCampaignsQuery request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        // A campaign belongs to exactly one place, so that it is asked about at most once.
        var running = (await ListAllowedAsync(CampaignSettings.DayOf(now), cancellationToken)).ToLookup(row => row.Type);

        var launches = new List<PublicLaunch>();
        foreach (var place in running[CampaignType.ProductLaunch.Code]
            .GroupBy(row => row.FirstDay!.Value).OrderByDescending(place => place.Key))
        {
            if (await PickAsync(place, now, cancellationToken) is { } launch)
                launches.Add(new PublicLaunch(place.Key, launch.Products[0]));
        }

        var featured = new List<PublicCampaignProduct>();
        foreach (var place in running[CampaignType.FeaturedProduct.Code]
            .GroupBy(row => row.Products[0].Taste).OrderBy(place => place.Key, StringComparer.Ordinal))
        {
            if (await PickAsync(place, now, cancellationToken) is { } one)
                featured.Add(one.Products[0]);
        }

        var spotlight = await PickAsync(running[CampaignType.BrandSpotlight.Code], now, cancellationToken);
        return new PublicCampaignsResponse(launches, featured, spotlight is null ? null : Describe(spotlight),
            await FindSeasonAsync([.. running[CampaignType.SeasonalCollection.Code]], now, cancellationToken));
    }

    /// <summary>They all belong to one season, because no two share a day. Closing it does not matter here.</summary>
    private async Task<PublicSeason?> FindSeasonAsync(
        IReadOnlyList<Campaign> joined, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var products = new List<PublicCampaignProduct>();
        foreach (var campaign in Turns.Order(joined, Random.Shared))
        {
            if (await FindShownAsync(campaign, now, cancellationToken) is { } one)
                products.AddRange(one.Products);
        }
        return products.Count > 0 && await context.ReadSeasonAsync(joined[0].SeasonId, cancellationToken) is { } season
            ? new PublicSeason(season.Name, season.Text, season.LastDay, products)
            : null;
    }

    /// <summary>Those that have this day, of brands that may have campaigns now.</summary>
    private async Task<IReadOnlyList<Campaign>> ListAllowedAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var running = await context.ListRunningAsync(today, cancellationToken);
        if (running.Count == 0)
            return [];
        var listed = (await brands.ListAsync(cancellationToken)).Select(brand => brand.Id).ToHashSet();
        listed.IntersectWith(running.Select(row => row.BrandId));
        var allowed = await gate.FindAllowedAsync(Activity.Campaigns, listed, cancellationToken);
        return [.. running.Where(row => allowed.Contains(row.BrandId))];
    }

    /// <summary>Null if none of those that share the place can be shown now.</summary>
    private async Task<Picked?> PickAsync(
        IEnumerable<Campaign> sharing, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var campaign in Turns.Order(sharing, Random.Shared))
        {
            if (await FindShownAsync(campaign, now, cancellationToken) is { } picked)
                return picked;
        }
        return null;
    }

    /// <summary>Null if something of it cannot be shown now.</summary>
    private async Task<Picked?> FindShownAsync(Campaign campaign, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var content = campaign.ReadContent();
        var shown = await parts.FindAsync(campaign.BrandId, content, cancellationToken);
        if (shown.Brand is not { } brand || CampaignProblem.Find(campaign, null, shown, now).Count > 0)
            return null;
        var products = shown.Products.ToDictionary(product => product.Id);
        return new Picked(campaign, brand, [.. content.ProductIds.Select(id => Describe(campaign.BrandId, brand, products[id]))]);
    }

    private static PublicCampaignProduct Describe(Guid brandId, ShownBrand brand, ShownProduct product) =>
        new(product.Id, brandId, brand.Slug, brand.Name, product.Title, product.Category, product.Taste, product.Notes,
            product.CoverImageId);

    private static PublicSpotlight Describe(Picked spotlight)
    {
        var (campaign, brand, products) = spotlight;
        return new PublicSpotlight(new PublicSpotlightBrand(brand.Slug, brand.Name, brand.Province),
            campaign.ImageId!.Value, campaign.ImageAlt ?? "", campaign.Text!, products);
    }

    private sealed record Picked(Campaign Campaign, ShownBrand Brand, IReadOnlyList<PublicCampaignProduct> Products);
}

internal static class GetPublicCampaignsEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/public/campaigns", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetPublicCampaignsQuery(), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .AllowAnonymous()
            .Produces<PublicCampaignsResponse>()
            .WithName("GetPublicCampaigns")
            .WithTags("Public");
}
