using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Campaigns.Domain;

internal static class SeasonStatus
{
    /// <summary>Never opened, so brands do not see it.</summary>
    public const string Draft = "draft";

    /// <summary>Takes requests until the last day for requests.</summary>
    public const string Open = "open";

    /// <summary>Takes no new requests. What was approved is still shown.</summary>
    public const string Closed = "closed";
}

/// <summary>What an operator fills in. All of it is needed to save.</summary>
internal sealed record SeasonContent(
    string? Name, string? Text, DateOnly? FirstDay, DateOnly? LastDay, DateOnly? LastRequestDay, int? ProductLimit)
{
    public const int MinName = 2;
    public const int MaxName = 40;
    public const int MinText = 20;
    public const int MaxText = 200;
    public const int ShortestPeriod = 7;
    public const int LongestPeriod = 31;

    /// <summary>How many days after today a season can start.</summary>
    public const int LongestWait = 365;
    public const int MinProducts = 1;
    public const int MaxProducts = 10;

    /// <summary>Everything that keeps the content from being saved.</summary>
    /// <param name="saved">
    /// What the season has now. A day that stays is not compared with today again, so that a running season can still be
    /// corrected.
    /// </param>
    /// <param name="now">The time of the change.</param>
    public IEnumerable<Error> Check(SeasonContent? saved, DateTimeOffset now)
    {
        if (!IsOneLine(Name, MinName, MaxName))
            yield return SeasonError.NameInvalid();
        if (!IsOneLine(Text, MinText, MaxText))
            yield return SeasonError.TextInvalid();

        var today = CampaignSettings.DayOf(now);
        if (FirstDay is not { } first
            || (first != saved?.FirstDay && (first <= today || first > today.AddDays(LongestWait))))
            yield return SeasonError.FirstDayInvalid();
        if (LastDay is not { } last || (last != saved?.LastDay && last < today)
            || (FirstDay is { } from && last.DayNumber - from.DayNumber + 1 is < ShortestPeriod or > LongestPeriod))
            yield return SeasonError.LastDayInvalid();
        if (LastRequestDay is not { } lastRequest || lastRequest > LastDay
            || (lastRequest != saved?.LastRequestDay && lastRequest < today))
            yield return SeasonError.RequestDayInvalid();

        if (ProductLimit is not (>= MinProducts and <= MaxProducts))
            yield return SeasonError.LimitInvalid();
    }

    private static bool IsOneLine(string? value, int shortest, int longest) =>
        value is not null && value.Length >= shortest && value.Length <= longest && !value.Any(CampaignContent.IsControl);
}

/// <summary>
/// A time of the year that brands can join with a product each. It belongs to no brand, and no two share a day. Whether it
/// is upcoming, running or ended follows from the date and is never stored.
/// </summary>
internal sealed class Season
{
    public required Guid Id { get; init; }
    public string Name { get; private set; } = "";
    public string Text { get; private set; } = "";
    public DateOnly FirstDay { get; private set; }
    public DateOnly LastDay { get; private set; }

    /// <summary>Can lie within the season.</summary>
    public DateOnly LastRequestDay { get; private set; }

    /// <summary>How many products can be approved.</summary>
    public int ProductLimit { get; private set; }
    public string Status { get; private set; } = SeasonStatus.Draft;

    /// <summary>Rises with every change, also of the content.</summary>
    public int Version { get; private set; } = 1;

    /// <summary>When the first product was approved. From then on the days never change.</summary>
    public DateTimeOffset? FirstApprovedAt { get; private set; }
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public int Days => LastDay.DayNumber - FirstDay.DayNumber + 1;

    public static Result<Season> Create(SeasonContent content, DateTimeOffset now)
    {
        var season = new Season { Id = Guid.CreateVersion7(now), CreatedAt = now };
        var written = season.Write(content, null, 0, now);
        return written.IsSuccess ? season : Result<Season>.Failure(written.Errors);
    }

    /// <summary>Replaces the whole content.</summary>
    /// <param name="version">The version that the operator saw.</param>
    /// <param name="content">The new content.</param>
    /// <param name="approved">How many products are approved now.</param>
    /// <param name="now">The time of the change.</param>
    public Result Change(int version, SeasonContent content, int approved, DateTimeOffset now)
    {
        if (Check(version, Status == SeasonStatus.Draft || !IsOver(now)) is { } refusal)
            return refusal;
        var saved = new SeasonContent(Name, Text, FirstDay, LastDay, LastRequestDay, ProductLimit);
        var written = Write(content, saved, approved, now);
        if (written.IsSuccess)
            Version++;
        return written;
    }

    /// <summary>Lets brands ask to join, for the first time or again.</summary>
    public Result Open(int version, DateTimeOffset now) =>
        MoveTo(SeasonStatus.Open, version, Status != SeasonStatus.Open && !HasRequestDayPassed(now), now);

    /// <summary>Ends new requests only.</summary>
    public Result Close(int version, DateTimeOffset now) =>
        MoveTo(SeasonStatus.Closed, version, Status == SeasonStatus.Open && !IsOver(now), now);

    /// <summary>Null if it can be deleted, which only a season that was never opened allows.</summary>
    public Error? CheckDelete(int version) => Check(version, Status == SeasonStatus.Draft);

    /// <summary>Whether a brand can ask to join now.</summary>
    public bool TakesRequests(DateTimeOffset now) => Status == SeasonStatus.Open && !HasRequestDayPassed(now);

    /// <summary>
    /// Fixes the days with the first approval. The version stays, so that other operators can still decide what they see.
    /// </summary>
    public void Admit(DateTimeOffset now) => FirstApprovedAt ??= now;

    /// <summary><c>upcoming</c>, <c>running</c> or <c>ended</c>, in every state.</summary>
    public string PhaseOn(DateOnly today)
    {
        if (today < FirstDay)
            return "upcoming";
        return today <= LastDay ? "running" : "ended";
    }

    /// <summary>Whether its last day has ended.</summary>
    public bool IsOver(DateTimeOffset now) => CampaignSettings.DayOf(now) > LastDay;

    private bool HasRequestDayPassed(DateTimeOffset now) => CampaignSettings.DayOf(now) > LastRequestDay;

    private Result MoveTo(string status, int version, bool isAllowed, DateTimeOffset now)
    {
        if (Check(version, isAllowed) is { } refusal)
            return refusal;
        (Status, UpdatedAt) = (status, now);
        Version++;
        return Result.Success();
    }

    private Error? Check(int version, bool isAllowed)
    {
        if (Version != version)
            return SeasonError.Changed();
        return isAllowed ? null : SeasonError.StateInvalid();
    }

    private Result Write(SeasonContent content, SeasonContent? saved, int approved, DateTimeOffset now)
    {
        var written = content with { Name = content.Name?.Trim(), Text = content.Text?.Trim() };
        var errors = written.Check(saved, now).ToList();
        if (errors.Count > 0)
            return Result.Failure(errors);
        if (FirstApprovedAt is not null && (written.FirstDay, written.LastDay) != (FirstDay, LastDay))
            return SeasonError.DaysFixed();
        if (written.ProductLimit < approved)
            return SeasonError.LimitTooLow();
        (Name, Text, ProductLimit) = (written.Name!, written.Text!, written.ProductLimit!.Value);
        (FirstDay, LastDay, LastRequestDay) = (written.FirstDay!.Value, written.LastDay!.Value, written.LastRequestDay!.Value);
        UpdatedAt = now;
        return Result.Success();
    }
}

/// <summary>A season with how many requests wait for an operator and how many are approved.</summary>
internal sealed record CountedSeason(Season Season, int Waiting, int Approved)
{
    public bool IsFull => Approved >= Season.ProductLimit;
}
