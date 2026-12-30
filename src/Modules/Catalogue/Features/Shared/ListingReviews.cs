using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Security;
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
    /// Locks the draft first, as every change to a version does, so that only one of several decisions, withdrawals and
    /// recalls goes through. Needs a transaction. Null if the product has no such version.
    /// </summary>
    public static async Task<ListingRevision?> LockRevisionAsync(this CatalogueDbContext context, Guid brandId,
        Guid productId, Guid revisionId, CancellationToken cancellationToken)
    {
        await context.LockDraftAsync(brandId, productId, cancellationToken);
        return await context.RevisionsOf(brandId, productId).Include(row => row.Approval)
            .SingleOrDefaultAsync(row => row.Id == revisionId, cancellationToken);
    }

    public static Task<ProductDraft?> LockDraftAsync(
        this CatalogueDbContext context, Guid brandId, Guid productId, CancellationToken cancellationToken) =>
        context.Drafts.FromSql(
            $"SELECT * FROM catalogue.drafts WHERE brand_id = {brandId} AND product_id = {productId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);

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
