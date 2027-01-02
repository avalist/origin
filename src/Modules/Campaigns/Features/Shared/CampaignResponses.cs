using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.Shared;

/// <param name="Title">That of the latest version, also if visitors cannot see it now.</param>
internal sealed record CampaignProductResponse(Guid Id, string? Title);

/// <summary>
/// <c>Decision</c> is <c>approved</c>, <c>returned</c>, <c>refused</c> or <c>stopped</c>, and <c>Reason</c> is null for an
/// approval. The owner never learns who decided.
/// </summary>
internal sealed record CampaignDecisionResponse(string Decision, string? Reason, DateTimeOffset DecidedAt);

/// <summary>
/// <c>Type</c> is <c>product_launch</c>, <c>featured_product</c>, <c>brand_spotlight</c> or <c>seasonal_collection</c>, which
/// alone has a <c>Season</c> and takes its days from there until it is approved. <c>Status</c> is <c>draft</c>,
/// <c>submitted</c>, <c>returned</c>, <c>taken_back</c>, <c>approved</c>, <c>refused</c>, <c>cancelled</c> or
/// <c>stopped</c>. <c>Phase</c> is <c>upcoming</c>, <c>running</c> or <c>ended</c> if it is approved, and null otherwise. Content that is
/// not filled in yet is null. <c>ImageAlt</c> is null until the request is sent. <c>EndedAt</c> is when it was cancelled or
/// stopped. <c>Problems</c> is empty unless the request waits or is approved and not over. <c>Decisions</c> has the latest first.
/// </summary>
internal sealed record CampaignResponse(
    Guid Id, string Type, string Status, string? Phase, int Version, IReadOnlyList<CampaignProductResponse> Products,
    string? Text, Guid? ImageId, string? ImageAlt, DateOnly? FirstDay, int? Days, DateOnly? LastDay,
    DateTimeOffset UpdatedAt, DateTimeOffset? SentAt, DateTimeOffset? EndedAt,
    IReadOnlyList<CampaignProblem> Problems, IReadOnlyList<CampaignDecisionResponse> Decisions, JoinedSeasonResponse? Season);

internal sealed class CampaignReader(
    CampaignsDbContext context, IPublishedProducts products, ShownParts parts, TimeProvider time)
{
    /// <param name="campaign">The campaign.</param>
    /// <param name="cancellationToken">Stops reading.</param>
    /// <param name="shown">What visitors can see of it now, if the caller has asked already.</param>
    /// <param name="season">The season that it joins, if the caller has asked already.</param>
    public async Task<CampaignResponse> DescribeAsync(
        Campaign campaign, CancellationToken cancellationToken, ShownCampaign? shown = null, CountedSeason? season = null)
    {
        var now = time.GetUtcNow();
        var content = campaign.ReadContent();
        var titles = await FindTitlesAsync(campaign.BrandId, content.ProductIds, cancellationToken);
        var decisions = campaign.FirstSentAt is null ? [] : await context.Decisions.AsNoTracking()
            .Where(row => row.BrandId == campaign.BrandId && row.CampaignId == campaign.Id)
            .OrderByDescending(row => row.CampaignVersion)
            .Select(row => new CampaignDecisionResponse(row.Decision, row.Reason, row.DecidedAt))
            .ToListAsync(cancellationToken);
        season ??= await FindSeasonAsync(campaign, cancellationToken);
        var days = campaign.DaysIn(season?.Season);
        var problems = campaign.IsOpen(now)
            ? CampaignProblem.Find(
                campaign, season, shown ?? await parts.FindAsync(campaign.BrandId, content, cancellationToken), now)
            : [];
        return new CampaignResponse(campaign.Id, campaign.Type, campaign.Status,
            campaign.PhaseOn(CampaignSettings.DayOf(now)), campaign.Version,
            Describe(content.ProductIds, titles), campaign.Text, campaign.ImageId, campaign.ImageAlt, days.FirstDay,
            days.Days, days.LastDay, campaign.UpdatedAt, campaign.SentAt, campaign.EndedAt, problems, decisions,
            season is null ? null : JoinedSeasonResponse.From(season, now));
    }

    /// <summary>Null unless it joins a season.</summary>
    public async Task<CountedSeason?> FindSeasonAsync(Campaign campaign, CancellationToken cancellationToken) =>
        await context.ReadSeasonAsync(campaign.SeasonId, cancellationToken) is { } season
            ? await context.CountAsync(season, cancellationToken)
            : null;

    public static IReadOnlyList<CampaignProductResponse> Describe(
        IEnumerable<Guid> productIds, IReadOnlyDictionary<Guid, string?> titles) =>
        [.. productIds.Select(id => new CampaignProductResponse(id, titles[id]))];

    /// <summary>A title for each product. Only those that visitors cannot see now need a read of their own.</summary>
    public async Task<IReadOnlyDictionary<Guid, string?>> FindTitlesAsync(
        Guid brandId, IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken)
    {
        var titles = (await products.FindAsync(brandId, productIds, cancellationToken))
            .ToDictionary(row => row.Id, row => (string?)row.Title);
        foreach (var id in productIds.Where(id => !titles.ContainsKey(id)).Distinct().ToList())
            titles[id] = await products.FindTitleAsync(brandId, id, cancellationToken);
        return titles;
    }
}
