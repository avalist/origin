namespace Origin.Modules.Catalogue.Domain;

/// <summary>What became of an approval. Worked out when asked, never stored.</summary>
internal static class ListingApprovalState
{
    public const string Valid = "valid";
    public const string Expired = "expired";

    /// <summary>An operator ended it, with a reason.</summary>
    public const string Withdrawn = "withdrawn";
}

/// <summary>
/// Makes one version a candidate for publishing. It shows nothing in public. It counts while it has not ended,
/// <see cref="ValidUntil"/> is in the future and the brand is approved for the category, which the caller must ask.
/// </summary>
internal sealed class ListingApproval
{
    public Guid BrandId { get; init; }
    public Guid ProductId { get; init; }
    public Guid RevisionId { get; init; }
    public Guid ApprovedBy { get; init; }
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset ValidUntil { get; init; }
    public DateTimeOffset? EndedAt { get; init; }
    public Guid? EndedBy { get; init; }

    /// <summary>Shown to the brand.</summary>
    public string? EndReason { get; init; }

    public string StateAt(DateTimeOffset now) => this switch
    {
        { EndedAt: not null } => ListingApprovalState.Withdrawn,
        _ => ValidUntil > now ? ListingApprovalState.Valid : ListingApprovalState.Expired
    };
}
