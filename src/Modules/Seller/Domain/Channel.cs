using System.Linq.Expressions;
using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class ChannelTypes
{
    public static IReadOnlyList<string> All { get; } =
        ["website", "facebook", "instagram", "line", "tiktok", "shopee", "lazada", "other"];
}

internal static class ChannelStatus
{
    /// <summary>Public while the approval of the brand counts. Nobody proved whose page it is.</summary>
    public const string Live = "live";

    /// <summary>Hidden until an operator passes it.</summary>
    public const string Review = "review";
    public const string Refused = "refused";

    public static IReadOnlyList<string> All { get; } = [Live, Review, Refused];
}

/// <summary>Why a channel went to review.</summary>
internal static class ChannelReviewCause
{
    /// <summary>The channel was hidden already, or the brand's review of the address never passed.</summary>
    public const string OpenReview = "open_review";

    /// <summary>Another brand had the address live or in review.</summary>
    public const string DuplicateAddress = "duplicate_address";

    /// <summary>An operator put it there, with a reason.</summary>
    public const string Operator = "operator";

    public static IReadOnlyList<string> All { get; } = [OpenReview, DuplicateAddress, Operator];
}

/// <summary>What is known about an address when a brand starts to use it.</summary>
/// <param name="HasOpenReview">Whether the brand has a <see cref="ChannelOpenReview"/> of it.</param>
/// <param name="IsUsedElsewhere">Whether a channel of another brand has it, live or in review.</param>
internal sealed record ChannelAddressUse(bool HasOpenReview, bool IsUsedElsewhere);

/// <summary>
/// An address that went to review for a brand and has not passed since. It outlives the channel, so that removing the
/// channel and adding the address again does not avoid the review.
/// </summary>
internal sealed record ChannelOpenReview(Guid BrandId, string Address);

/// <summary>A page or shop of a brand outside this site.</summary>
internal sealed class Channel
{
    public const int AddressLength = 500;

    /// <summary>The most that a brand can have at a time.</summary>
    public const int Limit = 10;

    public Guid Id { get; init; }
    public Guid BrandId { get; init; }

    /// <summary>One of <see cref="ChannelTypes.All"/>.</summary>
    public required string Type { get; init; }

    /// <summary>As <see cref="ChannelAddress.Normalize"/> returned it.</summary>
    public string Address { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? RemovedAt { get; private set; }

    public string Status { get; private set; } = ChannelStatus.Live;

    /// <summary>The latest cause for the current address. It stays after the review.</summary>
    public string? ReviewCause { get; private set; }

    /// <summary>What the operator who put it into review wrote for the owner. Null if the system did.</summary>
    public string? ReviewReason { get; private set; }
    public Guid? ReviewBy { get; private set; }
    public DateTimeOffset? ReviewAt { get; private set; }

    public Guid? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>Shown to the owner. Null if it passed.</summary>
    public string? DecisionReason { get; private set; }

    /// <summary>Rises with each change. An operator sends back the one that they saw.</summary>
    public int Version { get; private set; } = 1;

    /// <summary>The one place that says which channels can be public.</summary>
    public static Expression<Func<Channel, bool>> IsLive { get; } =
        row => row.RemovedAt == null && row.Status == ChannelStatus.Live;

    public static Channel Add(Guid brandId, string type, string address, ChannelAddressUse use, DateTimeOffset now)
    {
        var channel = new Channel { Id = Guid.CreateVersion7(now), BrandId = brandId, Type = type, CreatedAt = now };
        channel.Use(address, use, now);
        return channel;
    }

    /// <summary>
    /// What was decided about the earlier address says nothing about this one, but a hidden channel stays hidden.
    /// </summary>
    public void ChangeAddress(string address, ChannelAddressUse use, DateTimeOffset now)
    {
        Use(address, use, now);
        Version++;
    }

    public void Remove(DateTimeOffset now)
    {
        RemovedAt = now;
        Version++;
    }

    /// <summary>Hides the live channel that the operator saw.</summary>
    public Result StartReview(int seenVersion, string reason, Guid operatorId, DateTimeOffset now)
    {
        if (Version != seenVersion)
            return ChannelError.Changed();
        if (Status != ChannelStatus.Live)
            return ChannelError.NotLive();

        EnterReview(ChannelReviewCause.Operator, now);
        ReviewReason = reason.Trim();
        ReviewBy = operatorId;
        Version++;
        return Result.Success();
    }

    /// <summary>Shows the channel in review that the operator saw.</summary>
    public Result Pass(int seenVersion, Guid operatorId, DateTimeOffset now) =>
        Decide(seenVersion, ChannelStatus.Live, null, operatorId, now);

    public Result Refuse(int seenVersion, string reason, Guid operatorId, DateTimeOffset now) =>
        Decide(seenVersion, ChannelStatus.Refused, reason.Trim(), operatorId, now);

    private void Use(string address, ChannelAddressUse use, DateTimeOffset now)
    {
        Address = address;
        if (Status != ChannelStatus.Live || use.HasOpenReview)
            EnterReview(ChannelReviewCause.OpenReview, now);
        else if (use.IsUsedElsewhere)
            EnterReview(ChannelReviewCause.DuplicateAddress, now);
        else
            Forget();
    }

    private void EnterReview(string cause, DateTimeOffset now)
    {
        Forget();
        Status = ChannelStatus.Review;
        ReviewCause = cause;
        ReviewAt = now;
    }

    /// <summary>Leaves no trace of an earlier review. The audit records keep it.</summary>
    private void Forget()
    {
        (ReviewCause, ReviewReason, ReviewBy, ReviewAt) = (null, null, null, null);
        (DecidedBy, DecidedAt, DecisionReason) = (null, null, null);
    }

    private Result Decide(int seenVersion, string status, string? reason, Guid operatorId, DateTimeOffset now)
    {
        if (Status != ChannelStatus.Review || Version != seenVersion)
            return ChannelError.Changed();

        Status = status;
        DecisionReason = reason;
        DecidedBy = operatorId;
        DecidedAt = now;
        Version++;
        return Result.Success();
    }
}
