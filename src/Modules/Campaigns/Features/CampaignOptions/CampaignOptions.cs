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

namespace Origin.Modules.Campaigns.Features.CampaignOptions;

/// <summary>Everything that the form needs.</summary>
internal sealed record GetCampaignOptions : IQuery<Result<CampaignOptionsResponse>>;

/// <param name="Periods">The numbers of days to choose from.</param>
internal sealed record CampaignTypeOption(string Type, IReadOnlyList<int> Periods);

/// <param name="Taste">The code of the main taste, which decides the place of a Featured Product.</param>
internal sealed record CampaignProductOption(Guid Id, string Title, string Category, string Taste);

/// <param name="Alt">Empty for the banner.</param>
internal sealed record CampaignImageOption(Guid Id, string Alt);

/// <summary>
/// <c>IsOpen</c> says whether requests can be saved and sent now. <c>FirstDay</c> is the earliest first day and
/// <c>LastDay</c> the latest last day. <c>Shared</c> has every day on which approved campaigns of other brands have the
/// same place: for <c>product_launch</c> those that start on that day, for <c>featured_product</c> those with the same
/// <c>Taste</c>, which is null for other types. <c>OpenCount</c> is how many campaigns count towards <c>OpenLimit</c>.
/// </summary>
internal sealed record CampaignOptionsResponse(
    bool IsOpen, IReadOnlyList<CampaignTypeOption> Types, DateOnly FirstDay, DateOnly LastDay,
    IReadOnlyList<CampaignProductOption> Products, IReadOnlyList<CampaignImageOption> Images,
    IReadOnlyList<SharedDay> Shared, int OpenCount, int OpenLimit);

internal sealed class GetCampaignOptionsHandler(CampaignsDbContext context, CampaignAccess access, ShownParts parts,
    CampaignSettings settings, TimeProvider time)
    : IQueryHandler<GetCampaignOptions, Result<CampaignOptionsResponse>>
{
    public async Task<Result<CampaignOptionsResponse>> Handle(GetCampaignOptions request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var (firstDay, lastDay) = (CampaignSettings.EarliestFirstDay(now), settings.LatestLastDay(now));
        var (products, images) = await parts.ListAsync(access.BrandId, cancellationToken);
        var shared = SharedDay.AddUp(
            await context.FindBookingsOfOthersAsync(access.BrandId, firstDay, lastDay, cancellationToken), firstDay, lastDay);
        return new CampaignOptionsResponse(
            await access.IsOpenAsync(cancellationToken),
            [.. CampaignType.All.Select(type => new CampaignTypeOption(type.Code, type.Periods))], firstDay, lastDay,
            [.. products.Select(row => new CampaignProductOption(row.Id, row.Title, row.Category, row.Taste))],
            [.. images.Select(row => new CampaignImageOption(row.Id, row.Alt))], shared,
            await context.CountOpenAsync(access.BrandId, now, cancellationToken), settings.OpenLimit);
    }
}

/// <summary>Opens an image that can be chosen now.</summary>
internal sealed record OpenCampaignImage(Guid ImageId) : IQuery<Result<PublicStorefrontImageContent>>;

internal sealed class OpenCampaignImageHandler(CampaignAccess access, IPublicStorefronts storefronts)
    : IQueryHandler<OpenCampaignImage, Result<PublicStorefrontImageContent>>
{
    public Task<Result<PublicStorefrontImageContent>> Handle(OpenCampaignImage request, CancellationToken cancellationToken) =>
        storefronts.OpenImageAsync(access.BrandId, request.ImageId, cancellationToken);
}

internal static class CampaignOptionEndpoints
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/options", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetCampaignOptions(), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<CampaignOptionsResponse>()
            .WithName("GetCampaignOptions")
            .WithTags("Brand");

        endpoints.MapGet("/images/{imageId:guid}",
                async (Guid imageId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new OpenCampaignImage(imageId), cancellationToken))
                        .ToHttpResult(image => PrivateFileHttp.Image(image.Content, image.ContentType)))
            .Produces<Stream>(StatusCodes.Status200OK, "image/jpeg", "image/png")
            .ProducesProblems(StatusCodes.Status404NotFound, StatusCodes.Status503ServiceUnavailable)
            .WithName("OpenCampaignImage")
            .WithTags("Brand");
    }
}
