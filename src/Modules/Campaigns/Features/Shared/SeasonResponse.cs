using Origin.Modules.Campaigns.Domain;

namespace Origin.Modules.Campaigns.Features.Shared;

/// <summary>
/// A season as operators see it. <c>Status</c> is <c>draft</c>, <c>open</c> or <c>closed</c>. <c>Phase</c> is <c>upcoming</c>,
/// <c>running</c> or <c>ended</c> and follows from the date. <c>TakesRequests</c> says whether a brand can newly join now.
/// <c>AreDaysFixed</c> is true from the first approval on. <c>WaitingCount</c> is how many requests wait for an operator, and
/// <c>ApprovedCount</c> how many products have a place.
/// </summary>
internal sealed record SeasonResponse(
    Guid Id, string Name, string Text, DateOnly FirstDay, DateOnly LastDay, DateOnly LastRequestDay, int ProductLimit,
    string Status, string Phase, bool TakesRequests, bool AreDaysFixed, int WaitingCount, int ApprovedCount, int Version,
    DateTimeOffset? FirstApprovedAt, DateTimeOffset UpdatedAt)
{
    public static SeasonResponse From(CountedSeason counted, DateTimeOffset now)
    {
        var season = counted.Season;
        return new SeasonResponse(season.Id, season.Name, season.Text, season.FirstDay, season.LastDay, season.LastRequestDay,
            season.ProductLimit, season.Status, season.PhaseOn(CampaignSettings.DayOf(now)), season.TakesRequests(now),
            season.FirstApprovedAt is not null, counted.Waiting, counted.Approved, season.Version, season.FirstApprovedAt,
            season.UpdatedAt);
    }
}

/// <summary>
/// A season as owners see it, which never says who takes part. <c>TakesRequests</c> says whether a brand can newly join now.
/// Once <c>ApprovedCount</c> reaches <c>ProductLimit</c>, a request can only wait for a place.
/// </summary>
internal sealed record JoinedSeasonResponse(
    Guid Id, string Name, string Text, DateOnly FirstDay, DateOnly LastDay, DateOnly LastRequestDay, int ProductLimit,
    int ApprovedCount, bool TakesRequests)
{
    public static JoinedSeasonResponse From(CountedSeason counted, DateTimeOffset now)
    {
        var season = counted.Season;
        return new JoinedSeasonResponse(season.Id, season.Name, season.Text, season.FirstDay, season.LastDay,
            season.LastRequestDay, season.ProductLimit, counted.Approved, season.TakesRequests(now));
    }
}
