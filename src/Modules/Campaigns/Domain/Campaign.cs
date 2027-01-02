using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Campaigns.Domain;

internal static class CampaignStatus
{
    /// <summary>Never sent.</summary>
    public const string Draft = "draft";

    /// <summary>Waits for an operator.</summary>
    public const string Submitted = "submitted";

    /// <summary>An operator asks for a correction.</summary>
    public const string Returned = "returned";

    /// <summary>The owner took it back to change it.</summary>
    public const string TakenBack = "taken_back";

    public const string Approved = "approved";
    public const string Refused = "refused";
    public const string Cancelled = "cancelled";

    /// <summary>An operator ended an approved one for good.</summary>
    public const string Stopped = "stopped";
}

/// <summary>
/// The request of a brand for a campaign. Whether an approved one is upcoming, running or ended follows from the date
/// and is never stored.
/// </summary>
internal sealed class Campaign
{
    /// <summary>How many requests of one brand can stay unsent.</summary>
    public const int DraftLimit = 10;

    public required Guid BrandId { get; init; }
    public required Guid Id { get; init; }

    /// <summary>A code of <see cref="CampaignType"/>. It never changes.</summary>
    public required string Type { get; init; }

    /// <summary>The season that it joins, for that type only. It never changes.</summary>
    public Guid? SeasonId { get; init; }
    public string Status { get; private set; } = CampaignStatus.Draft;

    /// <summary>Rises with every change, also of the content.</summary>
    public int Version { get; private set; } = 1;
    public string? Text { get; private set; }
    public Guid? ImageId { get; private set; }

    /// <summary>The description in the storefront when the request was sent.</summary>
    public string? ImageAlt { get; private set; }

    /// <summary>Null, like <see cref="Days"/>, for a season until it is approved. See <see cref="DaysIn"/>.</summary>
    public DateOnly? FirstDay { get; private set; }
    public int? Days { get; private set; }
    public DateTimeOffset? FirstSentAt { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }

    /// <summary>When it was cancelled or stopped.</summary>
    public DateTimeOffset? EndedAt { get; private set; }
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>In no particular order. See <see cref="CampaignProduct.Position"/>.</summary>
    public List<CampaignProduct> Products { get; } = [];

    public DateOnly? LastDay => Days is { } days ? FirstDay?.AddDays(days - 1) : null;

    public CampaignContent ReadContent() =>
        new([.. Products.OrderBy(row => row.Position).Select(row => row.ProductId)], Text, ImageId, FirstDay, Days);

    /// <summary>Its own days, or those of its season while it has none.</summary>
    /// <param name="season">The season that it joins, if any.</param>
    public CampaignDays DaysIn(Season? season) => FirstDay is null && season is not null
        ? new CampaignDays(season.FirstDay, season.Days, season.LastDay)
        : new CampaignDays(FirstDay, Days, LastDay);

    /// <param name="brandId">The brand that asks.</param>
    /// <param name="type">A code of <see cref="CampaignType"/>.</param>
    /// <param name="season">The season to join, for that type only.</param>
    /// <param name="content">The content.</param>
    /// <param name="settings">The limits.</param>
    /// <param name="now">The time of the request.</param>
    public static Result<Campaign> Create(Guid brandId, string? type, Season? season, CampaignContent content,
        CampaignSettings settings, DateTimeOffset now)
    {
        if (CampaignType.Find(type) is not { } known)
            return CampaignError.TypeInvalid();
        // One that was never opened looks unknown.
        if (known.IsSeasonal ? season is null or { Status: SeasonStatus.Draft } : season is not null)
            return CampaignError.SeasonInvalid();
        if (season?.TakesRequests(now) == false)
            return SeasonError.Closed();
        var campaign = new Campaign
        {
            BrandId = brandId, Id = Guid.CreateVersion7(now), Type = known.Code, SeasonId = season?.Id, CreatedAt = now
        };
        var written = campaign.Write(content, settings, now);
        return written.IsSuccess ? campaign : Result<Campaign>.Failure(written.Errors);
    }

    /// <summary>Replaces the whole content.</summary>
    /// <param name="version">The version that the owner saw.</param>
    /// <param name="content">The new content.</param>
    /// <param name="settings">The limits.</param>
    /// <param name="now">The time of the change.</param>
    public Result Change(int version, CampaignContent content, CampaignSettings settings, DateTimeOffset now)
    {
        if (CheckEditable(version) is { } refusal)
            return refusal;
        var written = Write(content, settings, now);
        if (written.IsSuccess)
            Version++;
        return written;
    }

    /// <summary>Whether this request can be sent, apart from what visitors can see now and the limit of the brand.</summary>
    /// <param name="version">The version that the owner saw.</param>
    /// <param name="season">The season that it joins, if any.</param>
    /// <param name="settings">The limits.</param>
    /// <param name="now">The time of sending.</param>
    public Result CheckSend(int version, Season? season, CampaignSettings settings, DateTimeOffset now)
    {
        if (CheckEditable(version) is { } refusal)
            return refusal;
        // One that was sent before can be corrected until the season ends.
        if (season is not null && (FirstSentAt is null ? !season.TakesRequests(now) : season.IsOver(now)))
            return SeasonError.Closed();
        var type = CampaignType.Find(Type)!;
        var content = ReadContent();
        var errors = content.Missing(type).ToList();
        if (errors.Count > 0)
            return Result.Failure(errors.Prepend(CampaignError.Incomplete()));
        // The days can have become too early since they were saved.
        errors = [.. content.Check(type, settings, now)];
        return errors.Count > 0 ? Result.Failure(errors) : Result.Success();
    }

    /// <summary>Hands the request to the operators. The caller has asked <see cref="CheckSend"/>.</summary>
    public void Send(string? imageAlt, DateTimeOffset now)
    {
        ImageAlt = imageAlt;
        FirstSentAt ??= now;
        SentAt = now;
        MoveTo(CampaignStatus.Submitted, now);
    }

    /// <summary>Null if the owner can delete it, which only a request that was never sent allows.</summary>
    public Error? CheckDelete(int version) => Check(version, Status == CampaignStatus.Draft);

    /// <summary>
    /// Whether an operator can decide this about exactly the version that they saw. Approving again also needs
    /// <see cref="IsOutdatedBy"/>, which the caller asks.
    /// </summary>
    /// <param name="version">The version that the operator saw.</param>
    /// <param name="decision">The status that it would get.</param>
    /// <param name="now">The time of the decision.</param>
    public Error? CheckDecide(int version, string decision, DateTimeOffset now) => Check(version, decision switch
    {
        CampaignStatus.Stopped => IsApprovedAndNotOver(now),
        CampaignStatus.Approved => Status == CampaignStatus.Submitted || IsApprovedAndNotOver(now),
        _ => Status == CampaignStatus.Submitted
    });

    /// <summary>Whether it still waits, and did so for so long that it can no longer start on its first day.</summary>
    public bool HasFirstDayPassed(DateTimeOffset now) =>
        Status == CampaignStatus.Submitted && FirstDay < CampaignSettings.EarliestFirstDay(now);

    /// <summary>Whether this day is one of its approved days.</summary>
    public bool IsRunningOn(DateOnly day) => PhaseOn(day) == "running";

    /// <summary>Whether it is approved, but with another version of this product than the given one.</summary>
    public bool IsOutdatedBy(Guid productId, Guid revisionId) => Status == CampaignStatus.Approved
        && Products.Any(row => row.ProductId == productId && row.RevisionId != revisionId);

    /// <summary>
    /// Keeps which version of each product was approved, also when it is approved again. The caller has asked
    /// <see cref="CheckDecide"/>, what visitors can see now and whether the season has a place.
    /// </summary>
    /// <param name="products">The version of each product.</param>
    /// <param name="season">The season that it joins, if any. Its days become those of the campaign and stay fixed.</param>
    /// <param name="operatorId">Who decided.</param>
    /// <param name="now">The time of the decision.</param>
    public CampaignDecision Approve(
        IReadOnlyCollection<ApprovedProduct> products, Season? season, Guid operatorId, DateTimeOffset now)
    {
        if (season is not null)
        {
            season.Admit(now);
            (FirstDay, Days) = (season.FirstDay, season.Days);
        }
        foreach (var row in Products)
            row.Keep(products.Single(product => product.Id == row.ProductId));
        return Decide(CampaignStatus.Approved, null, operatorId, now);
    }

    /// <summary>
    /// Returns, refuses or stops it. What was approved stays on record. The caller has asked <see cref="CheckDecide"/>.
    /// </summary>
    /// <param name="status">
    /// <see cref="CampaignStatus.Returned"/>, <see cref="CampaignStatus.Refused"/> or <see cref="CampaignStatus.Stopped"/>.
    /// </param>
    /// <param name="reason">For the owner.</param>
    /// <param name="operatorId">Who decided.</param>
    /// <param name="now">The time of the decision.</param>
    public CampaignDecision Decline(string status, string reason, Guid operatorId, DateTimeOffset now)
    {
        if (status == CampaignStatus.Stopped)
            EndedAt = now;
        return Decide(status, reason.Trim(), operatorId, now);
    }

    /// <summary>Lets the owner change it again, which ends an approval at once. Not once an approved one has started.</summary>
    public Result TakeBack(int version, DateTimeOffset now)
    {
        var isAllowed = Status == CampaignStatus.Submitted || PhaseOn(CampaignSettings.DayOf(now)) == "upcoming";
        if (Check(version, isAllowed) is { } refusal)
            return refusal;
        foreach (var row in Products)
            row.Keep(null);
        if (SeasonId is not null)
            (FirstDay, Days) = (null, null);
        MoveTo(CampaignStatus.TakenBack, now);
        return Result.Success();
    }

    /// <summary>Ends it for good. What was approved stays on record. A draft is deleted instead.</summary>
    public Result Cancel(int version, DateTimeOffset now)
    {
        var isAllowed = Status is CampaignStatus.Submitted or CampaignStatus.Returned or CampaignStatus.TakenBack
            || IsApprovedAndNotOver(now);
        if (Check(version, isAllowed) is { } refusal)
            return refusal;
        MoveTo(CampaignStatus.Cancelled, now);
        EndedAt = now;
        return Result.Success();
    }

    /// <summary>
    /// Whether it counts towards the limit of the brand. A waiting request counts until somebody decides or ends it,
    /// also after its first day has come.
    /// </summary>
    public bool IsOpen(DateTimeOffset now) =>
        Status == CampaignStatus.Submitted || IsApprovedAndNotOver(now);

    /// <summary>Whether it still has approved days, today or later.</summary>
    public bool IsApprovedAndNotOver(DateTimeOffset now) => PhaseOn(CampaignSettings.DayOf(now)) is "upcoming" or "running";

    /// <summary><c>upcoming</c>, <c>running</c> or <c>ended</c> if it is approved.</summary>
    public string? PhaseOn(DateOnly today)
    {
        if (Status != CampaignStatus.Approved)
            return null;
        if (today < FirstDay)
            return "upcoming";
        return today <= LastDay ? "running" : "ended";
    }

    private CampaignDecision Decide(string status, string? reason, Guid operatorId, DateTimeOffset now)
    {
        var decision = new CampaignDecision
        {
            BrandId = BrandId, Id = Guid.CreateVersion7(now), CampaignId = Id, CampaignVersion = Version, Decision = status,
            Reason = reason, DecidedBy = operatorId, DecidedAt = now
        };
        MoveTo(status, now);
        return decision;
    }

    private void MoveTo(string status, DateTimeOffset now)
    {
        (Status, UpdatedAt) = (status, now);
        Version++;
    }

    private Error? CheckEditable(int version) =>
        Check(version, Status is CampaignStatus.Draft or CampaignStatus.Returned or CampaignStatus.TakenBack);

    private Error? Check(int version, bool isAllowed)
    {
        if (Version != version)
            return CampaignError.Changed();
        return isAllowed ? null : CampaignError.StateInvalid();
    }

    private Result Write(CampaignContent content, CampaignSettings settings, DateTimeOffset now)
    {
        var type = CampaignType.Find(Type)!;
        var written = content.For(type);
        var errors = written.Check(type, settings, now).ToList();
        if (errors.Count > 0)
            return Result.Failure(errors);

        // A product that stays keeps its row.
        var kept = Products.ToDictionary(row => row.ProductId);
        Products.Clear();
        Products.AddRange(written.ProductIds.Select((id, position) =>
        {
            var product = kept.GetValueOrDefault(id) ?? new CampaignProduct { BrandId = BrandId, CampaignId = Id, ProductId = id };
            product.Position = position;
            return product;
        }));
        (Text, ImageId, ImageAlt) = (written.Text, written.ImageId, null);
        (FirstDay, Days, UpdatedAt) = (written.FirstDay, written.Days, now);
        return Result.Success();
    }
}

/// <summary>When a campaign is shown. Null for what is not chosen yet.</summary>
internal sealed record CampaignDays(DateOnly? FirstDay, int? Days, DateOnly? LastDay);

internal sealed class CampaignProduct
{
    public required Guid BrandId { get; init; }
    public required Guid CampaignId { get; init; }
    public required Guid ProductId { get; init; }
    public int Position { get; set; }

    /// <summary>The published version that an operator approved. Null, like the facts below, unless the campaign was approved.</summary>
    public Guid? RevisionId { get; private set; }
    public string? Category { get; private set; }

    /// <summary>The code of the main taste, which is the place of a Featured Product.</summary>
    public string? Taste { get; private set; }

    /// <summary>Null forgets what was approved.</summary>
    public void Keep(ApprovedProduct? product) =>
        (RevisionId, Category, Taste) = (product?.RevisionId, product?.Category, product?.Taste);
}

/// <summary>The published version of a product at the moment of an approval.</summary>
internal sealed record ApprovedProduct(Guid Id, Guid RevisionId, string Category, string Taste);

/// <summary>What an operator decided about one version of a request. It never changes.</summary>
internal sealed record CampaignDecision
{
    public const int ShortestReason = 10;
    public const int LongestReason = 1000;

    public required Guid BrandId { get; init; }
    public required Guid Id { get; init; }
    public required Guid CampaignId { get; init; }
    public required int CampaignVersion { get; init; }

    /// <summary><c>approved</c>, <c>returned</c>, <c>refused</c> or <c>stopped</c>.</summary>
    public required string Decision { get; init; }

    /// <summary>For the owner. Null for an approval.</summary>
    public string? Reason { get; init; }
    public required Guid DecidedBy { get; init; }
    public required DateTimeOffset DecidedAt { get; init; }
}
