using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.Shared;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.ListCampaigns;

internal sealed record ListCampaignsQuery : IQuery<Result<IReadOnlyList<CampaignSummary>>>;

/// <summary>
/// A request without its text, image and decisions. The fields are those of <see cref="CampaignResponse"/>, and
/// <c>SeasonName</c> is null unless it joins a season.
/// </summary>
internal sealed record CampaignSummary(
    Guid Id, string Type, string Status, string? Phase, int Version, IReadOnlyList<CampaignProductResponse> Products,
    DateOnly? FirstDay, int? Days, DateOnly? LastDay, DateTimeOffset UpdatedAt, string? SeasonName);

internal sealed class ListCampaignsHandler(
    CampaignsDbContext context, CampaignAccess access, CampaignReader reader, TimeProvider time)
    : IQueryHandler<ListCampaignsQuery, Result<IReadOnlyList<CampaignSummary>>>
{
    public async Task<Result<IReadOnlyList<CampaignSummary>>> Handle(
        ListCampaignsQuery request, CancellationToken cancellationToken)
    {
        var campaigns = await context.Campaigns.AsNoTracking().Include(row => row.Products)
            .Where(row => row.BrandId == access.BrandId)
            .OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id)
            .ToListAsync(cancellationToken);
        var titles = await reader.FindTitlesAsync(access.BrandId,
            [.. campaigns.SelectMany(row => row.Products).Select(row => row.ProductId).Distinct()], cancellationToken);
        var seasons = await context.ReadSeasonsAsync(campaigns, cancellationToken);
        var today = CampaignSettings.DayOf(time.GetUtcNow());
        return Result<IReadOnlyList<CampaignSummary>>.Success(
        [
            .. from row in campaigns
               let season = row.SeasonId is { } id ? seasons[id] : null
               let days = row.DaysIn(season)
               select new CampaignSummary(row.Id, row.Type, row.Status, row.PhaseOn(today), row.Version,
                   CampaignReader.Describe(row.ReadContent().ProductIds, titles), days.FirstDay, days.Days, days.LastDay,
                   row.UpdatedAt, season?.Name)
        ]);
    }
}

internal static class ListCampaignsEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ListCampaignsQuery(), cancellationToken))
                    .ToHttpResult(campaigns => TypedResults.Ok(campaigns)))
            .Produces<IReadOnlyList<CampaignSummary>>()
            .WithName("ListCampaigns")
            .WithTags("Brand");
}
