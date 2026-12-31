using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.Shared;

internal sealed class ProductAccess(IBrandContext caller, IVerifiedBrands brands, IRestrictions restrictions, IActivityGate gate,
    CatalogueDbContext context, IActorContext actor, TimeProvider time)
{
    public Guid BrandId => caller.BrandId;

    public static Error Forbidden() => Error.Forbidden("product_scope_denied", "This category is outside the approved scope.");

    /// <summary>The same for another brand's product.</summary>
    public static Error Unknown() => Error.NotFound("product_unknown", "This draft was not found.");

    public async Task<Result<string[]>> CategoriesAsync(CancellationToken cancellationToken)
    {
        var allowed = await gate.CheckAsync(Activity.BrandOnboarding, BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];
        var brand = await brands.FindAsync(BrandId, cancellationToken);
        if (brand is null)
            return Forbidden();
        return brand.Facts.Categories.Where(category => TaxonomySchema.AllowsField(category, "format")).ToArray();
    }

    public Task<Result<ProductDraft>> FindAsync(Guid id, CancellationToken cancellationToken) =>
        FindAsync(id, forUpdate: false, cancellationToken);

    /// <summary>
    /// Locks the draft. Everything that changes a draft, its images or its versions takes this lock, so that a version
    /// holds exactly the draft that was seen.
    /// </summary>
    public Task<Result<ProductDraft>> FindEditableAsync(Guid id, CancellationToken cancellationToken) =>
        FindAsync(id, forUpdate: true, cancellationToken);

    private async Task<Result<ProductDraft>> FindAsync(Guid id, bool forUpdate, CancellationToken cancellationToken)
    {
        var scope = await CategoriesAsync(cancellationToken);
        if (!scope.TryGetValue(out var categories))
            return scope.Errors[0];
        // Serialize all writers before reading the version or changing dependent rows.
        var draft = forUpdate
            ? await context.LockDraftAsync(BrandId, id, cancellationToken)
            : await context.Drafts.SingleOrDefaultAsync(
                row => row.BrandId == BrandId && row.ProductId == id, cancellationToken);
        if (draft is null)
            return Unknown();
        if (!categories.Contains(draft.Attributes.Category))
            return Forbidden();
        return draft;
    }

    /// <summary>The versions of a product of the caller's brand.</summary>
    public IQueryable<ListingRevision> Revisions(Guid productId) =>
        context.RevisionsOf(BrandId, productId);

    public Task<LatestRevision?> FindLatestAsync(Guid productId, CancellationToken cancellationToken) =>
        context.LatestOf(BrandId, productId).Select(LatestRevision.Of).FirstOrDefaultAsync(cancellationToken);

    /// <summary>Whether an operator hides the product. The brand can still edit and publish it.</summary>
    public async Task<bool> IsRestrictedAsync(Guid productId, CancellationToken cancellationToken) =>
        (await restrictions.FindAsync(BrandId, cancellationToken)).HiddenProducts.Contains(productId);

    public async Task LoadSectionsAsync(ProductDraft draft, CancellationToken cancellationToken)
    {
        var entry = context.Entry(draft);
        await entry.Collection(row => row.Variants).LoadAsync(cancellationToken);
        await entry.Collection(row => row.Tastes).LoadAsync(cancellationToken);
        await entry.Collection(row => row.Tags).LoadAsync(cancellationToken);
        await entry.Collection(row => row.Images).Query().Where(row => row.State == ImageState.Active)
            .LoadAsync(cancellationToken);
    }

    public void Record(ProductDraft draft, string action)
    {
        draft.Advance(time.GetUtcNow());
        Audit(action, new AuditTarget("product", draft.ProductId.ToString()));
    }

    public void Audit(string action, AuditTarget target, AuditChanges? changes = null) =>
        context.AppendAudit(new AuditEntry(action, new AuditActor("brand_user", actor.AccountId!.Value.ToString()),
            target, AuditOutcome.Success)
        {
            Scope = new AuditTarget("brand", BrandId.ToString()),
            Changes = changes
        }, time);
}

internal sealed record VariantResponse(Guid Id, int Grams, Guid Format, Guid? Grind, string PriceThb, string Availability)
{
    public static VariantResponse From(ProductVariant row) =>
        new(row.Id, row.Grams, row.Format, row.Grind, ToThb(row.Satang), row.Availability);

    public static VariantResponse From(RevisionVariant row) =>
        new(row.Id, row.Grams, row.Format, row.Grind, ToThb(row.Satang), row.Availability);

    private static string ToThb(long satang) => (satang / 100m).ToString("F2", CultureInfo.InvariantCulture);
}

/// <summary>
/// <c>Review</c> is the latest version, or null if the product was never published. <c>CanPublish</c> says that nothing is
/// missing, and that the draft differs from a latest version that is published or in review.
/// <c>IsRestricted</c> says that an operator hides the product, which publishing does not change.
/// </summary>
internal sealed record DraftResponse(Guid Id, int Version, string Category, string Title, string? Description,
    string? Claims, AttributesV1 Attributes, VariantResponse[] Variants, string? Availability,
    Guid[] Tastes, Guid? PrimaryTaste, Guid[] Tags, string? Notes,
    Guid[] ImageIds, Guid? CoverImageId, string[] Missing, TaxonomyTermResponse[] RetiredTerms,
    ListingReviewResponse? Review, bool CanPublish, bool IsRestricted)
{
    public static DraftResponse From(ProductDraft draft, IEnumerable<TaxonomyTerm> terms, LatestRevision? latest,
        bool isRestricted)
    {
        var retired = terms.Where(term => term.Retired).ToArray();
        var missing = draft.Missing(retired);
        var isUnchanged = latest is not null && ListingRevision.IsUp(latest.Review.Status) && latest.DraftVersion == draft.Version;
        return new(draft.ProductId, draft.Version, draft.Attributes.Category, draft.Title, draft.Description,
            draft.Claims, draft.Attributes.Values, [.. draft.Variants.OrderBy(row => row.Id).Select(VariantResponse.From)],
            ProductVariant.DeriveAvailability(draft.Variants.Select(row => row.Availability)),
            [.. draft.Tastes.Select(row => row.TermId).Order()], draft.PrimaryTaste,
            [.. draft.Tags.Select(row => row.TermId).Order()], draft.Notes,
            [.. draft.Images.OrderBy(row => row.Position).Select(row => row.Id)], draft.CoverImageId,
            missing, [.. retired.Select(TaxonomyTermResponse.From)], latest?.Review,
            missing.Length == 0 && !isUnchanged, isRestricted);
    }
}
