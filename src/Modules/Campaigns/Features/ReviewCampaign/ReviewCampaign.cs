using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.Shared;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.ReviewCampaign;

/// <summary>Everything that an operator needs to decide a request. One that was never sent looks unknown.</summary>
internal sealed record ReviewCampaignQuery(Guid BrandId, Guid Id) : IQuery<Result<ReviewedCampaignResponse>>;

/// <summary>
/// The version that visitors can see now. Apart from <c>Id</c> and <c>Title</c> everything is null if they cannot see the
/// product. An approval names <c>RevisionId</c>. <c>Taste</c> is the code of the main taste, and <c>Notes</c> the tasting
/// notes.
/// </summary>
internal sealed record ReviewedProductResponse(
    Guid Id, string? Title, Guid? RevisionId, string? Category, string? Taste, string? Notes);

/// <summary>What the preview says about the brand. <c>Slug</c> is the address of its shop.</summary>
internal sealed record ReviewedBrandResponse(string Name, string Province, string? Slug);

/// <summary>
/// <c>Brand</c> is null while the brand is hidden or not approved. <c>Sharing</c> is the highest number of approved
/// campaigns of other brands in the same place on any one of the days. It is null unless the request waits or is approved,
/// while the place is unknown because the product is hidden, and for a request that joins a <c>Season</c>. <c>Problems</c> is empty unless the request waits or is
/// approved and not over. <c>Decisions</c> has the latest first. The other fields are those that the owner reads.
/// </summary>
internal sealed record ReviewedCampaignResponse(
    Guid Id, Guid BrandId, ReviewedBrandResponse? Brand, string Type, string Status, string? Phase, int Version,
    IReadOnlyList<ReviewedProductResponse> Products, string? Text, Guid? ImageId, string? ImageAlt, DateOnly? FirstDay,
    int? Days, DateOnly? LastDay, DateTimeOffset? SentAt, DateTimeOffset? EndedAt, int? Sharing,
    IReadOnlyList<CampaignProblem> Problems, IReadOnlyList<CampaignDecisionResponse> Decisions, SeasonResponse? Season);

internal sealed class ReviewCampaignHandler(CampaignsDbContext context, CampaignReader reader, ShownParts parts,
    IVerifiedBrands brands, IShopAddresses addresses, TimeProvider time)
    : IQueryHandler<ReviewCampaignQuery, Result<ReviewedCampaignResponse>>
{
    public async Task<Result<ReviewedCampaignResponse>> Handle(
        ReviewCampaignQuery request, CancellationToken cancellationToken)
    {
        if (await context.ReadSentAsync(request.BrandId, request.Id, cancellationToken) is not { } campaign)
            return CampaignError.Unknown();

        var shown = await parts.FindAsync(campaign.BrandId, campaign.ReadContent(), cancellationToken);
        var season = await reader.FindSeasonAsync(campaign, cancellationToken);
        var facts = (await brands.FindAsync(campaign.BrandId, cancellationToken))?.Facts;
        var brand = facts is null ? null : new ReviewedBrandResponse(
            facts.PublicName, facts.Province, await addresses.FindSlugAsync(campaign.BrandId, cancellationToken));
        var read = await reader.DescribeAsync(campaign, cancellationToken, shown, season);
        return new ReviewedCampaignResponse(read.Id, campaign.BrandId, brand, read.Type, read.Status, read.Phase, read.Version,
            [.. read.Products.Select(product => Describe(product, shown))], read.Text, read.ImageId, read.ImageAlt,
            read.FirstDay, read.Days, read.LastDay, read.SentAt, read.EndedAt,
            await CountSharingAsync(campaign, shown, cancellationToken), read.Problems, read.Decisions,
            season is null ? null : SeasonResponse.From(season, time.GetUtcNow()));
    }

    private static ReviewedProductResponse Describe(CampaignProductResponse product, ShownCampaign shown)
    {
        var now = shown.Products.FirstOrDefault(row => row.Id == product.Id);
        return new ReviewedProductResponse(product.Id, product.Title, now?.RevisionId, now?.Category, now?.Taste, now?.Notes);
    }

    private async Task<int?> CountSharingAsync(Campaign campaign, ShownCampaign shown, CancellationToken cancellationToken)
    {
        if (campaign.Status is not (CampaignStatus.Submitted or CampaignStatus.Approved)
            || campaign.SeasonId is not null
            || campaign is not { FirstDay: { } firstDay, Days: { } days, LastDay: { } lastDay })
            return null;
        string? taste = null;
        if (campaign.Type == CampaignType.FeaturedProduct.Code)
        {
            // An approval fixed the place, but approving a new version again would move it to the taste of that version.
            var taken = campaign.Products[0].Taste;
            taste = campaign.IsOpen(time.GetUtcNow()) ? shown.Products.FirstOrDefault()?.Taste ?? taken : taken;
            if (taste is null)
                return null;
        }
        var others = await context.FindBookingsOfOthersAsync(campaign.BrandId, firstDay, lastDay, cancellationToken);
        return SharedDay.Highest(others, new Booking(campaign.Type, taste, firstDay, days, 1));
    }
}

/// <summary>Opens the image of a request for its preview, or the cover of one of its products.</summary>
internal sealed record OpenReviewedPicture(Guid BrandId, Guid Id, Guid? ProductId) : IQuery<Result<PictureContent>>;

internal sealed record PictureContent(Stream Content, string ContentType);

internal sealed class OpenReviewedPictureHandler(
    CampaignsDbContext context, ShownParts parts, IPublishedProducts products, IPublicStorefronts storefronts)
    : IQueryHandler<OpenReviewedPicture, Result<PictureContent>>
{
    /// <summary>What visitors cannot see now has no picture.</summary>
    public async Task<Result<PictureContent>> Handle(OpenReviewedPicture request, CancellationToken cancellationToken)
    {
        if (await context.ReadSentAsync(request.BrandId, request.Id, cancellationToken) is not { } campaign)
            return CampaignError.Unknown();
        var shown = await parts.FindAsync(campaign.BrandId, campaign.ReadContent(), cancellationToken);
        if (request.ProductId is { } productId)
        {
            if (shown.Products.All(product => product.Id != productId))
                return CampaignError.PictureUnknown();
            var cover = await products.OpenCoverAsync(campaign.BrandId, productId, cancellationToken);
            return cover.Map(row => new PictureContent(row.Content, row.ContentType));
        }

        if (shown.Image is not { } image)
            return CampaignError.PictureUnknown();
        var opened = await storefronts.OpenImageAsync(campaign.BrandId, image.Id, cancellationToken);
        return opened.Map(row => new PictureContent(row.Content, row.ContentType));
    }
}

internal static class ReviewCampaignEndpoints
{
    public const string Path = "/brands/{brandId:guid}/campaigns/{id:guid}";

    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(Path, async (Guid brandId, Guid id, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ReviewCampaignQuery(brandId, id), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<ReviewedCampaignResponse>()
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("GetSentCampaign")
            .WithTags("Admin");

        endpoints.MapGet(Path + "/image",
                async (Guid brandId, Guid id, ISender sender, CancellationToken cancellationToken) =>
                    Send(await sender.Send(new OpenReviewedPicture(brandId, id, null), cancellationToken)))
            .Produces<Stream>(StatusCodes.Status200OK, "image/jpeg", "image/png")
            .ProducesProblems(StatusCodes.Status404NotFound, StatusCodes.Status503ServiceUnavailable)
            .WithName("OpenSentCampaignImage")
            .WithTags("Admin");

        endpoints.MapGet(Path + "/products/{productId:guid}/cover",
                async (Guid brandId, Guid id, Guid productId, ISender sender, CancellationToken cancellationToken) =>
                    Send(await sender.Send(new OpenReviewedPicture(brandId, id, productId), cancellationToken)))
            .Produces<Stream>(StatusCodes.Status200OK, "image/jpeg", "image/png")
            .ProducesProblems(StatusCodes.Status404NotFound, StatusCodes.Status503ServiceUnavailable)
            .WithName("OpenSentCampaignCover")
            .WithTags("Admin");
    }

    private static Microsoft.AspNetCore.Http.IResult Send(Result<PictureContent> opened) =>
        opened.ToHttpResult(picture => PrivateFileHttp.Image(picture.Content, picture.ContentType));
}
