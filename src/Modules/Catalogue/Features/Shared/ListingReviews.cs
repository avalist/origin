using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.Shared;

/// <summary>What the requests of operators about listings share.</summary>
internal static class ListingReviews
{
    /// <summary>One product of one brand.</summary>
    public const string Path = "/brands/{brandId:guid}/listings/{productId:guid}";

    public const string RevisionPath = Path + "/revisions/{revisionId:guid}";

    /// <summary>Whether the brand is approved for the category now. Ask every time, because this can end at any moment.</summary>
    public static async Task<bool> CoversAsync(
        this IVerifiedBrands brands, Guid brandId, string category, CancellationToken cancellationToken) =>
        await brands.FindAsync(brandId, cancellationToken) is { } brand && brand.Facts.Categories.Contains(category);

    /// <summary>
    /// Locks the draft first, as every change to a version does, so that only the first of several actions counts. Needs
    /// a transaction. Fails if the version is unknown or no longer the latest.
    /// </summary>
    public static async Task<Result<ListingRevision>> LockLatestAsync(this CatalogueDbContext context, Guid brandId,
        Guid productId, Guid revisionId, CancellationToken cancellationToken)
    {
        await context.LockDraftAsync(brandId, productId, cancellationToken);
        var latest = await context.FindLatestAsync(brandId, productId, cancellationToken);
        if (latest?.Id == revisionId)
            return latest;
        return await context.RevisionsOf(brandId, productId).AnyAsync(row => row.Id == revisionId, cancellationToken)
            ? ListingError.Changed()
            : ListingError.Unknown();
    }

    public static Task<ProductDraft?> LockDraftAsync(
        this CatalogueDbContext context, Guid brandId, Guid productId, CancellationToken cancellationToken) =>
        context.Drafts.FromSql(
            $"SELECT * FROM catalogue.drafts WHERE brand_id = {brandId} AND product_id = {productId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);

    /// <summary>
    /// Keeps the date if this is the first version that is published, records a restock, and tells other modules about the
    /// version. The lock on the draft must be held, and the sizes with their live values must be loaded.
    /// </summary>
    public static async Task RecordPublicationAsync(this CatalogueDbContext context, ListingRevision revision,
        DateTimeOffset at, RecoverySettings recovery, TimeProvider time, CancellationToken cancellationToken)
    {
        var product = await context.Products.SingleAsync(
            row => row.BrandId == revision.BrandId && row.Id == revision.ProductId, cancellationToken);
        product.WasPublished(at);
        await context.RecordSaleAsync(product, revision, at, cancellationToken);
        context.AppendEvent(
            new ListingPublished(revision.Id, revision.Version, revision.BrandId, revision.ProductId, at), recovery, time);
    }

    /// <summary>
    /// Everything that changes live availability calls it in the same transaction, for the published version. The lock on
    /// the draft must be held, and the sizes with their live values must be loaded.
    /// </summary>
    public static async Task RecordSaleAsync(this CatalogueDbContext context, Product product, ListingRevision revision,
        DateTimeOffset at, CancellationToken cancellationToken)
    {
        var last = await context.Restocks.Where(row => row.BrandId == product.BrandId && row.ProductId == product.Id)
            .MaxAsync(row => (DateTimeOffset?)row.OccurredAt, cancellationToken);
        if (product.IsRestock(revision.IsOnSale, at, last))
            context.Restocks.Add(new Restock(Guid.CreateVersion7(at), product.BrandId, product.Id, at));
    }

    public static Task LoadOffersAsync(
        this CatalogueDbContext context, ListingRevision revision, CancellationToken cancellationToken) =>
        context.Entry(revision).Collection(row => row.Variants).Query().Include(row => row.Offer)
            .LoadAsync(cancellationToken);

    /// <summary>The record holds no content and no reason.</summary>
    public static void AuditByOperator(this CatalogueDbContext context, string action, ListingRevision revision,
        IActorContext actor, TimeProvider time, AuditChanges? changes = null) =>
        context.AppendAudit(new AuditEntry(action, new AuditActor("operator", actor.AccountId!.Value.ToString()),
            new AuditTarget("listing", revision.Id.ToString()), AuditOutcome.Success)
        {
            Scope = new AuditTarget("brand", revision.BrandId.ToString()),
            Changes = changes
        }, time);

    /// <summary>A reason that the brand reads. It can have several lines. PostgreSQL cannot store a null character.</summary>
    public static void BrandReason<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(value => value?.Trim().Length is >= ListingRevision.ShortestReason and <= ListingRevision.ReasonLength
                && !value.Any(character => char.IsControl(character) && character is not ('\r' or '\n')))
            .WithErrorCode("reason_invalid")
            .WithMessage($"Give a reason of {ListingRevision.ShortestReason} to {ListingRevision.ReasonLength} characters.");
}
