using Origin.BuildingBlocks.Domain;

namespace Origin.Modules.Catalogue.Domain;

/// <summary>What became of an approval. Worked out when asked, never stored.</summary>
internal static class ListingApprovalState
{
    public const string Valid = "valid";
    public const string Expired = "expired";

    /// <summary>An operator ended it, with a reason.</summary>
    public const string Withdrawn = "withdrawn";

    /// <summary>The brand is not approved for the category now. The approval counts again once it is.</summary>
    public const string BrandNotEligible = "brand_not_eligible";
}

/// <summary>
/// Makes one version a candidate for publishing. It shows nothing in public. It counts while it has not ended,
/// <see cref="ValidUntil"/> is in the future and the brand is approved for the category, which the caller must ask.
/// </summary>
internal sealed class ListingApproval
{
    /// <summary>The longest that an approval lasts.</summary>
    public const int Months = 12;

    public Guid BrandId { get; init; }
    public Guid ProductId { get; init; }
    public Guid RevisionId { get; init; }
    public Guid ApprovedBy { get; init; }
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset ValidUntil { get; init; }
    public DateTimeOffset? EndedAt { get; private set; }
    public Guid? EndedBy { get; private set; }

    /// <summary>Shown to the brand.</summary>
    public string? EndReason { get; private set; }

    public string StateAt(DateTimeOffset now, bool brandIsEligible) => this switch
    {
        { EndedAt: not null } => ListingApprovalState.Withdrawn,
        _ when ValidUntil <= now => ListingApprovalState.Expired,
        _ => brandIsEligible ? ListingApprovalState.Valid : ListingApprovalState.BrandNotEligible
    };

    /// <summary>The latest day that an operator can choose now as the last one of an approval.</summary>
    public static DateOnly LatestEndsOn(DateTimeOffset now) => ThaiDay.Of(now.AddMonths(Months)).AddDays(-1);

    public void Withdraw(string reason, Guid operatorId, DateTimeOffset now)
    {
        EndedAt = now;
        EndedBy = operatorId;
        EndReason = reason;
    }
}
