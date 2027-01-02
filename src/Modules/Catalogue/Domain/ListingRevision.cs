using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Catalogue.Domain;

/// <summary>The latest version of a product decides alone. An earlier one never takes its place.</summary>
internal static class RevisionStatus
{
    /// <summary>
    /// The only status that can be shown, and only while the brand is approved for the category. It is never permission
    /// to show the product in public.
    /// </summary>
    public const string Published = "published";

    /// <summary>Hidden until an operator passes it.</summary>
    public const string Review = "review";
    public const string Refused = "refused";

    /// <summary>The brand took it down.</summary>
    public const string Unpublished = "unpublished";

    /// <summary>A later version was published.</summary>
    public const string Replaced = "replaced";
}

/// <summary>Why a version went to review.</summary>
internal static class ListingReviewCause
{
    /// <summary>No version of any product of the brand has ever passed a review.</summary>
    public const string FirstProduct = "first_product";

    /// <summary>The previous version of the product still needed a review.</summary>
    public const string OpenReview = "open_review";

    /// <summary>An operator put it there, with a reason.</summary>
    public const string Operator = "operator";
}

internal sealed record RevisionVariant(Guid BrandId, Guid ProductId, Guid RevisionId, Guid Id, int Grams, Guid Format,
    Guid? Grind, long Satang, string Availability)
{
    /// <summary>Null until the first live change.</summary>
    public RevisionOffer? Offer { get; private set; }

    public long LiveSatang => Offer?.Satang ?? Satang;
    public string LiveAvailability => Offer?.Availability ?? Availability;

    public void ChangeOffer(long satang, string availability)
    {
        Offer ??= new RevisionOffer
        {
            BrandId = BrandId, ProductId = ProductId, RevisionId = RevisionId, VariantId = Id, Availability = availability
        };
        Offer.Satang = satang;
        Offer.Availability = availability;
    }
}

/// <summary>A term at the version, and so with the label, that it had when the version was published.</summary>
internal sealed record RevisionTerm(Guid BrandId, Guid ProductId, Guid RevisionId, Guid TermId, int TermVersion);

internal sealed record RevisionImage(Guid BrandId, Guid ProductId, Guid RevisionId, Guid ImageId, int Position);

/// <summary>
/// One numbered version of a product, exactly as it was published. Only what happens to it afterwards can change, and the
/// live price and availability beside it.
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

    /// <summary>
    /// The version of the draft that was copied, or a later one that differs from it only by the live changes that the
    /// draft followed.
    /// </summary>
    public int DraftVersion { get; private set; }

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

    /// <summary>Who published it, also if it went to review first.</summary>
    public Guid SubmittedBy { get; init; }
    public DateTimeOffset SubmittedAt { get; init; }

    public IReadOnlyCollection<RevisionVariant> Variants => _variants;
    public IReadOnlyCollection<RevisionTerm> Terms => _terms;
    public IReadOnlyCollection<RevisionImage> Images => _images;

    public string Status { get; private set; } = RevisionStatus.Published;

    /// <summary>
    /// From the moment it goes to review until it passes. Refusing, unpublishing and replacing leave it as it is, so
    /// that the next version goes to review too.
    /// </summary>
    public bool NeedsReview { get; private set; }

    /// <summary>The latest cause. It stays after the review.</summary>
    public string? ReviewCause { get; private set; }

    /// <summary>What the operator who put it into review wrote for the brand. Null if the system did.</summary>
    public string? ReviewReason { get; private set; }
    public Guid? ReviewBy { get; private set; }
    public DateTimeOffset? ReviewAt { get; private set; }

    public Guid? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>Shown to the brand. Null if it passed.</summary>
    public string? DecisionReason { get; private set; }

    /// <summary>The first time that it passed a review. Never cleared.</summary>
    public DateTimeOffset? PassedAt { get; private set; }
    public Guid? UnpublishedBy { get; private set; }
    public DateTimeOffset? UnpublishedAt { get; private set; }

    public int Version { get; private set; } = 1;

    /// <summary>
    /// Goes up with each change of live values. Separate from <see cref="Version"/>, so that a new price never makes an
    /// operator's decision fail.
    /// </summary>
    public int OffersVersion { get; private set; } = 1;

    /// <summary>Whether a size is available now. The sizes with their live values must be loaded.</summary>
    public bool IsOnSale => _variants.Exists(row => row.LiveAvailability == "available");

    /// <summary>Whether a version with this status is already on its way, so that the same draft needs no other one.</summary>
    public static bool IsUp(string status) => status is RevisionStatus.Published or RevisionStatus.Review;

    /// <summary>
    /// Copies a complete draft, or names every part that stops it. The new version is published, or in review if the
    /// brand is not trusted yet or <paramref name="previous"/> still needs a review. The caller then replaces
    /// <paramref name="previous"/>, the latest version. <paramref name="terms"/> are the terms that the draft uses.
    /// </summary>
    public static Result<ListingRevision> Publish(ProductDraft draft, IReadOnlyCollection<TaxonomyTerm> terms,
        string brandName, int number, ListingRevision? previous, bool brandHasPassed, Guid accountId, DateTimeOffset now)
    {
        var missing = draft.Missing(terms.Where(term => term.Retired));
        if (missing.Length > 0)
        {
            return Result<ListingRevision>.Failure(missing
                .Select(part => Error.Validation("required", "Complete this part.", part)).Prepend(ListingError.Incomplete()));
        }
        if (previous is not null && IsUp(previous.Status) && previous.DraftVersion == draft.Version)
            return ListingError.Unchanged();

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
        if (!brandHasPassed)
            revision.EnterReview(ListingReviewCause.FirstProduct, now);
        else if (previous?.NeedsReview == true)
            revision.EnterReview(ListingReviewCause.OpenReview, now);
        return revision;
    }

    /// <summary>A later version takes its place. One that the brand took down stays as it is.</summary>
    public void Replace()
    {
        if (Status == RevisionStatus.Unpublished)
            return;
        Status = RevisionStatus.Replaced;
        Version++;
    }

    public Result Unpublish(Guid accountId, DateTimeOffset now)
    {
        if (!IsUp(Status) && Status != RevisionStatus.Refused)
            return ListingError.NotPublished();

        Status = RevisionStatus.Unpublished;
        UnpublishedBy = accountId;
        UnpublishedAt = now;
        Version++;
        return Result.Success();
    }

    /// <summary>
    /// Changes the live values of a published version that is the latest, and lets <paramref name="draft"/> follow.
    /// <paramref name="offers"/> has every variant once. Returns the variants that changed, which can be none.
    /// </summary>
    public Result<OfferChange[]> ChangeOffers(
        int seenOffersVersion, IReadOnlyCollection<Offer> offers, ProductDraft draft, DateTimeOffset now)
    {
        if (Status != RevisionStatus.Published)
            return ListingError.NotPublished();
        if (OffersVersion != seenOffersVersion)
            return ListingError.Changed();
        if (offers.Count != _variants.Count
            || !_variants.Select(row => row.Id).ToHashSet().SetEquals(offers.Select(row => row.VariantId)))
            return ListingError.OffersInvalid();

        var changes = _variants.OrderBy(row => row.Id).Join(offers, row => row.Id, offer => offer.VariantId,
                (row, offer) => new OfferChange(new Offer(row.Id, row.LiveSatang, row.LiveAvailability), offer))
            .Where(change => change.Before != change.After).ToArray();
        if (changes.Length == 0)
            return changes;

        foreach (var after in changes.Select(change => change.After))
            _variants.Single(row => row.Id == after.VariantId).ChangeOffer(after.Satang, after.Availability);
        OffersVersion++;

        var heldDraft = DraftVersion == draft.Version;
        if (draft.Follow(changes, now) && heldDraft)
            DraftVersion = draft.Version;
        return changes;
    }

    /// <summary>Hides the published version that the operator saw. The audit record keeps an earlier decision.</summary>
    public Result StartReview(int seenVersion, string reason, Guid operatorId, DateTimeOffset now)
    {
        if (Version != seenVersion)
            return ListingError.Changed();
        if (Status != RevisionStatus.Published)
            return ListingError.NotPublished();

        EnterReview(ListingReviewCause.Operator, now);
        ReviewReason = reason.Trim();
        ReviewBy = operatorId;
        DecidedBy = null;
        DecidedAt = null;
        DecisionReason = null;
        Version++;
        return Result.Success();
    }

    /// <summary>
    /// Publishes the version in review that the operator saw. <paramref name="terms"/> are the terms of this version as
    /// they are now.
    /// </summary>
    public Result Pass(int seenVersion, bool brandIsEligible, IEnumerable<TaxonomyTerm> terms, Guid operatorId,
        DateTimeOffset now)
    {
        if (!IsInReview(seenVersion))
            return ListingError.Changed();
        if (!brandIsEligible)
            return ListingError.BrandNotEligible();
        if (terms.Any(term => term.Retired))
            return ListingError.TermRetired();

        Decide(RevisionStatus.Published, null, operatorId, now);
        NeedsReview = false;
        PassedAt ??= now;
        return Result.Success();
    }

    /// <summary>Always possible for a version in review, so that a version that cannot pass does not stay there.</summary>
    public Result Refuse(int seenVersion, string reason, Guid operatorId, DateTimeOffset now)
    {
        if (!IsInReview(seenVersion))
            return ListingError.Changed();

        Decide(RevisionStatus.Refused, reason.Trim(), operatorId, now);
        return Result.Success();
    }

    private bool IsInReview(int seenVersion) => Status == RevisionStatus.Review && Version == seenVersion;

    private void EnterReview(string cause, DateTimeOffset now)
    {
        Status = RevisionStatus.Review;
        NeedsReview = true;
        ReviewCause = cause;
        ReviewAt = now;
    }

    private void Decide(string status, string? reason, Guid operatorId, DateTimeOffset now)
    {
        Status = status;
        DecisionReason = reason;
        DecidedBy = operatorId;
        DecidedAt = now;
        Version++;
    }
}
