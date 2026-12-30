using Origin.BuildingBlocks.Domain;
using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Catalogue.Domain;

internal static class RevisionStatus
{
    /// <summary>Waits for a decision. A product has at most one such version.</summary>
    public const string Submitted = "submitted";
    public const string Recalled = "recalled";
    public const string CorrectionRequired = "correction_required";
    public const string Rejected = "rejected";
    public const string Approved = "approved";
}

internal sealed record RevisionVariant(Guid BrandId, Guid ProductId, Guid RevisionId, Guid Id, int Grams, Guid Format,
    Guid? Grind, long Satang, string Availability);

/// <summary>A term at the version, and so with the label, that it had when the listing was submitted.</summary>
internal sealed record RevisionTerm(Guid BrandId, Guid ProductId, Guid RevisionId, Guid TermId, int TermVersion);

internal sealed record RevisionImage(Guid BrandId, Guid ProductId, Guid RevisionId, Guid ImageId, int Position);

/// <summary>
/// One numbered version of a product, exactly as it was submitted. Only what happens to it afterwards can change.
/// </summary>
internal sealed class ListingRevision
{
    public const int ReasonLength = 1000;
    public const int ShortestReason = 10;

    private readonly List<RevisionVariant> _variants = [];
    private readonly List<RevisionTerm> _terms = [];
    private readonly List<RevisionImage> _images = [];

    public Guid BrandId { get; init; }
    public Guid ProductId { get; init; }
    public Guid Id { get; init; }

    /// <summary>Counts up from 1 within the product.</summary>
    public int Number { get; init; }

    /// <summary>The version of the draft that was copied.</summary>
    public int DraftVersion { get; init; }

    /// <summary>The public name of the brand at that time.</summary>
    public required string BrandName { get; init; }

    public required string Category { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public string? Claims { get; init; }
    public string? Notes { get; init; }
    public required AttributeDocument Attributes { get; init; }
    public Guid PrimaryTaste { get; init; }
    public Guid CoverImageId { get; init; }
    public Guid SubmittedBy { get; init; }
    public DateTimeOffset SubmittedAt { get; init; }

    public IReadOnlyCollection<RevisionVariant> Variants => _variants;
    public IReadOnlyCollection<RevisionTerm> Terms => _terms;
    public IReadOnlyCollection<RevisionImage> Images => _images;

    public string Status { get; private set; } = RevisionStatus.Submitted;
    public Guid? RecalledBy { get; private set; }
    public DateTimeOffset? RecalledAt { get; private set; }
    public Guid? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>Shown to the brand. Empty for an approval.</summary>
    public string? DecisionReason { get; private set; }

    /// <summary>Set once an operator approved this version, also after the approval ended.</summary>
    public ListingApproval? Approval { get; private set; }

    public int Version { get; private set; } = 1;

    /// <summary>
    /// Copies a complete draft, or names every part that stops it. <paramref name="terms"/> are the terms that the
    /// draft uses.
    /// </summary>
    public static Result<ListingRevision> Submit(ProductDraft draft, IReadOnlyCollection<TaxonomyTerm> terms,
        string brandName, int number, Guid accountId, DateTimeOffset now)
    {
        var missing = draft.Missing(terms.Where(term => term.Retired));
        if (missing.Length > 0)
        {
            return Result<ListingRevision>.Failure(missing
                .Select(part => Error.Validation("required", "Complete this part.", part)).Prepend(ListingError.Incomplete()));
        }

        var revision = new ListingRevision
        {
            BrandId = draft.BrandId, ProductId = draft.ProductId, Id = Guid.CreateVersion7(now), Number = number,
            DraftVersion = draft.Version, BrandName = brandName, Category = draft.Attributes.Category, Title = draft.Title,
            Description = draft.Description!, Claims = draft.Claims, Notes = draft.Notes, Attributes = draft.Attributes,
            PrimaryTaste = draft.PrimaryTaste!.Value, CoverImageId = draft.CoverImageId!.Value,
            SubmittedBy = accountId, SubmittedAt = now
        };
        revision._variants.AddRange(draft.Variants.Select(row => new RevisionVariant(row.BrandId, row.ProductId, revision.Id,
            row.Id, row.Grams, row.Format, row.Grind, row.Satang, row.Availability)));
        revision._terms.AddRange(terms.Select(term =>
            new RevisionTerm(draft.BrandId, draft.ProductId, revision.Id, term.Id, term.Version)));
        revision._images.AddRange(draft.Images.Select(image =>
            new RevisionImage(image.BrandId, image.ProductId, revision.Id, image.Id, image.Position)));
        return revision;
    }

    /// <summary>Takes it back before an operator decides. It stays in the history.</summary>
    public Result Recall(Guid accountId, DateTimeOffset now)
    {
        if (FindClosed() is { } closed)
            return closed;

        Status = RevisionStatus.Recalled;
        RecalledBy = accountId;
        RecalledAt = now;
        Version++;
        return Result.Success();
    }

    /// <summary>
    /// Approves the version that the operator saw. An earlier approval of the product goes on. <paramref name="endsOn"/>
    /// is the last day that the operator chose, or null for 12 months. <paramref name="terms"/> are the terms of this
    /// version as they are now.
    /// </summary>
    public Result Approve(int seenVersion, DateOnly? endsOn, bool brandIsEligible, IEnumerable<TaxonomyTerm> terms,
        Guid operatorId, DateTimeOffset now)
    {
        if (FindStale(seenVersion) is { } stale)
            return stale;
        if (!brandIsEligible)
            return ListingError.BrandNotEligible();
        if (terms.Any(term => term.Retired))
            return ListingError.TermRetired();
        var latest = now.AddMonths(ListingApproval.Months);
        var end = endsOn is { } day ? ThaiDay.EndOf(day) : latest;
        if (end <= now || end > latest)
            return ListingError.EndInvalid();

        Decide(RevisionStatus.Approved, null, operatorId, now);
        Approval = new ListingApproval
        {
            BrandId = BrandId, ProductId = ProductId, RevisionId = Id, ApprovedBy = operatorId, StartedAt = now, ValidUntil = end
        };
        return Result.Success();
    }

    /// <summary>
    /// Asks for corrections or rejects. <paramref name="status"/> is <see cref="RevisionStatus.CorrectionRequired"/> or
    /// <see cref="RevisionStatus.Rejected"/>.
    /// </summary>
    public Result Decline(int seenVersion, string status, string reason, Guid operatorId, DateTimeOffset now)
    {
        if (FindStale(seenVersion) is { } stale)
            return stale;

        Decide(status, reason.Trim(), operatorId, now);
        return Result.Success();
    }

    /// <summary>
    /// Ends the approval at once. Also possible while the brand itself is not approved, so that the version does not
    /// count again later.
    /// </summary>
    public Result Withdraw(string reason, Guid operatorId, DateTimeOffset now)
    {
        if (Approval?.StateAt(now, brandIsEligible: true) != ListingApprovalState.Valid)
            return ListingError.NotApproved();

        Approval.Withdraw(reason.Trim(), operatorId, now);
        Version++;
        return Result.Success();
    }

    private void Decide(string status, string? reason, Guid operatorId, DateTimeOffset now)
    {
        Status = status;
        DecisionReason = reason;
        DecidedBy = operatorId;
        DecidedAt = now;
        Version++;
    }

    private Error? FindStale(int seenVersion) =>
        FindClosed() ?? (Version == seenVersion ? null : ListingError.Changed());

    private Error? FindClosed() => Status switch
    {
        RevisionStatus.Submitted => null,
        RevisionStatus.Recalled => ListingError.NotWaiting(),
        _ => ListingError.Decided()
    };
}
