using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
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

/// <param name="Periods">The numbers of days to choose from. Empty if a season decides them.</param>
internal sealed record CampaignTypeOption(string Type, IReadOnlyList<int> Periods);

/// <param name="Taste">The code of the main taste, which decides the place of a Featured Product.</param>
internal sealed record CampaignProductOption(Guid Id, string Title, string Category, string Taste);

/// <param name="Alt">Empty for the banner.</param>
internal sealed record CampaignImageOption(Guid Id, string Alt);

/// <summary>
/// A season that takes requests, with the fields of <see cref="JoinedSeasonResponse"/>. <c>CampaignId</c> is the request of the
/// brand that is in the way of another one, or null.
/// </summary>
internal sealed record CampaignSeasonOption(
    Guid Id, string Name, string Text, DateOnly FirstDay, DateOnly LastDay, DateOnly LastRequestDay, int ProductLimit,
    int ApprovedCount, bool TakesRequests, Guid? CampaignId);

/// <summary>
/// <c>IsOpen</c> says whether requests can be saved and sent now. <c>FirstDay</c> is the earliest first day and
/// <c>LastDay</c> the latest last day. <c>Shared</c> has every day on which approved campaigns of other brands have the
/// same place: for <c>product_launch</c> those that start on that day, for <c>featured_product</c> those with the same
/// <c>Taste</c>, which is null for other types. <c>OpenCount</c> is how many campaigns count towards <c>OpenLimit</c>.
/// <c>Seasons</c> are those that take requests, earliest first day first.
/// </summary>
internal sealed record CampaignOptionsResponse(
    bool IsOpen, IReadOnlyList<CampaignTypeOption> Types, DateOnly FirstDay, DateOnly LastDay,
    IReadOnlyList<CampaignProductOption> Products, IReadOnlyList<CampaignImageOption> Images,
    IReadOnlyList<SharedDay> Shared, int OpenCount, int OpenLimit, IReadOnlyList<CampaignSeasonOption> Seasons);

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
            await context.CountOpenAsync(access.BrandId, now, cancellationToken), settings.OpenLimit,
            await ListSeasonsAsync(now, cancellationToken));
    }

    private async Task<IReadOnlyList<CampaignSeasonOption>> ListSeasonsAsync(
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        var open = await context.Seasons.AsNoTracking().Where(row => row.Status == SeasonStatus.Open)
            .OrderBy(row => row.FirstDay).ToListAsync(cancellationToken);
        var seasons = open.Where(row => row.TakesRequests(now)).ToList();
        if (seasons.Count == 0)
            return [];
        var own = await context.Campaigns.AsNoTracking()
            .Where(row => row.BrandId == access.BrandId && row.SeasonId != null && row.Status != CampaignStatus.Refused
                && row.Status != CampaignStatus.Cancelled && row.Status != CampaignStatus.Stopped)
            .ToDictionaryAsync(row => row.SeasonId.GetValueOrDefault(), row => row.Id, cancellationToken);
        return
        [
            .. from counted in await context.CountAsync(seasons, cancellationToken)
               let season = JoinedSeasonResponse.From(counted, now)
               select new CampaignSeasonOption(season.Id, season.Name, season.Text, season.FirstDay, season.LastDay,
                   season.LastRequestDay, season.ProductLimit, season.ApprovedCount, season.TakesRequests,
                   own.TryGetValue(season.Id, out var campaign) ? campaign : null)
        ];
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
