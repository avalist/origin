using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.Shared;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.ListSentCampaigns;

/// <summary>
/// <c>Filter</c> is <c>submitted</c> for what an operator must decide, oldest sent first, <c>approved</c>, newest sent first,
/// or <c>outdated</c> for approved campaigns that stay hidden until an operator approves a new version of a product, earliest
/// first day first and all at once. Without one it is <c>submitted</c>. <c>SeasonId</c> leaves only the requests for that
/// season.
/// </summary>
internal sealed record ListSentCampaignsQuery(string? Filter, string? Cursor, int? Limit, Guid? SeasonId)
     : IQuery<Result<SentCampaignPage>>;

/// <summary>
/// <c>BrandName</c> is null while visitors cannot see the brand. <c>Phase</c> is <c>upcoming</c>, <c>running</c> or
/// <c>ended</c> if it is approved, and null otherwise. <c>SeasonName</c> is null unless it joins a season, which gives the
/// days until it is approved.
/// </summary>
internal sealed record SentCampaignResponse(
    Guid Id, Guid BrandId, string? BrandName, string Type, string Status, string? Phase, DateOnly? FirstDay, int? Days,
    DateOnly? LastDay, DateTimeOffset SentAt, string? SeasonName);

internal sealed record SentCampaignPage(IReadOnlyList<SentCampaignResponse> Items, string? NextCursor);

internal sealed class ListSentCampaignsValidator : AbstractValidator<ListSentCampaignsQuery>
{
    public const string Outdated = "outdated";

    public ListSentCampaignsValidator()
    {
        RuleFor(query => query.Filter)
            .Must(value => value is null or CampaignStatus.Submitted or CampaignStatus.Approved or Outdated)
            .WithErrorCode("filter_invalid").WithMessage("Choose submitted, approved or outdated.");
        RuleFor(query => query.Limit).InclusiveBetween(1, 100)
            .WithErrorCode("limit_invalid").WithMessage("Ask for 1 to 100 campaigns.");
        RuleFor(query => query.Cursor).Must(cursor => cursor is null || PageCursor.TryRead(cursor, out _))
            .WithErrorCode("cursor_invalid").WithMessage("The cursor is not valid.");
    }
}

internal sealed class ListSentCampaignsHandler(
    CampaignsDbContext context, ShownParts parts, IDiscoverableBrands brands, TimeProvider time)
    : IQueryHandler<ListSentCampaignsQuery, Result<SentCampaignPage>>
{
    private const int DefaultLimit = 50;

    public async Task<Result<SentCampaignPage>> Handle(ListSentCampaignsQuery request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        if (request.Filter == ListSentCampaignsValidator.Outdated)
        {
            return new SentCampaignPage(await DescribeAsync(
                await ListOutdatedAsync(request.SeasonId, now, cancellationToken), now, cancellationToken), null);
        }

        var limit = request.Limit ?? DefaultLimit;
        var status = request.Filter ?? CampaignStatus.Submitted;
        var campaigns = context.Campaigns.AsNoTracking().Where(row => row.Status == status
            && (request.SeasonId == null || row.SeasonId == request.SeasonId));
        PageCursor? after = request.Cursor is { } value && PageCursor.TryRead(value, out var cursor) ? cursor : null;
        campaigns = status == CampaignStatus.Submitted ? OldestFirst(campaigns, after) : NewestFirst(campaigns, after);

        // One more than asked for shows whether another page exists.
        var found = await campaigns.Take(limit + 1).ToListAsync(cancellationToken);
        var page = found.Take(limit).ToList();
        return new SentCampaignPage(await DescribeAsync(page, now, cancellationToken),
            found.Count > limit ? new PageCursor(page[^1].SentAt!.Value, page[^1].Id).Write() : null);
    }

    private async Task<IReadOnlyList<SentCampaignResponse>> DescribeAsync(
        IReadOnlyList<Campaign> campaigns, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var names = campaigns.Count == 0 ? [] : (await brands.ListAsync(cancellationToken))
            .ToDictionary(brand => brand.Id, brand => brand.PublicName);
        var seasons = await context.ReadSeasonsAsync(campaigns, cancellationToken);
        var today = CampaignSettings.DayOf(now);
        return
        [
            .. from row in campaigns
               let season = row.SeasonId is { } id ? seasons[id] : null
               let days = row.DaysIn(season)
               select new SentCampaignResponse(row.Id, row.BrandId, names.GetValueOrDefault(row.BrandId), row.Type, row.Status,
                   row.PhaseOn(today), days.FirstDay, days.Days, days.LastDay, row.SentAt!.Value, season?.Name)
        ];
    }

    /// <summary>Asked each time and not kept, so that it is right even if a notice was lost.</summary>
    private async Task<IReadOnlyList<Campaign>> ListOutdatedAsync(
        Guid? seasonId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var outdated = new List<Campaign>();
        foreach (var campaign in (await context.ListNotOverAsync(now, cancellationToken))
            .Where(row => seasonId is null || row.SeasonId == seasonId)
            .OrderBy(row => row.FirstDay).ThenBy(row => row.Id))
        {
            var shown = await parts.FindAsync(campaign.BrandId, campaign.ReadContent(), cancellationToken);
            var codes = CampaignProblem.Find(campaign, null, shown, now).Select(problem => problem.Code).ToList();
            // Without every product there is nothing complete to approve again.
            if (codes.Contains(CampaignProblem.ProductChanged) && !codes.Contains(CampaignProblem.ProductNotShown))
                outdated.Add(campaign);
        }
        return outdated;
    }

    private static IQueryable<Campaign> OldestFirst(IQueryable<Campaign> campaigns, PageCursor? after)
    {
        if (after is { } cursor)
        {
            campaigns = campaigns.Where(row => row.SentAt > cursor.OccurredAt
                || (row.SentAt == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) > 0));
        }
        return campaigns.OrderBy(row => row.SentAt).ThenBy(row => row.Id);
    }

    private static IQueryable<Campaign> NewestFirst(IQueryable<Campaign> campaigns, PageCursor? after)
    {
        if (after is { } cursor)
        {
            campaigns = campaigns.Where(row => row.SentAt < cursor.OccurredAt
                || (row.SentAt == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) < 0));
        }
        return campaigns.OrderByDescending(row => row.SentAt).ThenByDescending(row => row.Id);
    }
}

internal static class ListSentCampaignsEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/campaigns",
                async ([AsParameters] ListSentCampaignsQuery query, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(query, cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<SentCampaignPage>()
            .ProducesProblems(StatusCodes.Status400BadRequest)
            .WithName("ListSentCampaigns")
            .WithTags("Admin");
}
