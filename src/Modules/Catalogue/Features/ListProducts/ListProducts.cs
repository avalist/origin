using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.ListProducts;

/// <summary>
/// <c>Review</c> is the latest version, or null if the product was never published. <c>Availability</c> is the live one
/// while that version is published, and otherwise the one of the draft.
/// </summary>
internal sealed record ProductSummary(Guid Id, string Category, string Title, int Version, DateTimeOffset UpdatedAt,
    string? Availability, string[] Missing, ListingReviewResponse? Review);

internal sealed record ListProductsQuery(int Offset, int Limit) : IQuery<Result<ProductSummary[]>>;

internal sealed class ListProductsValidator : AbstractValidator<ListProductsQuery>
{
    public ListProductsValidator()
    {
        RuleFor(row => row.Offset).GreaterThanOrEqualTo(0).WithErrorCode("offset_invalid").WithMessage("Use a nonnegative offset.");
        RuleFor(row => row.Limit).InclusiveBetween(1, 100).WithErrorCode("limit_invalid").WithMessage("Request 1 to 100 drafts.");
    }
}

internal sealed class ListProductsHandler(CatalogueDbContext context, ProductAccess access)
    : IQueryHandler<ListProductsQuery, Result<ProductSummary[]>>
{
    public async Task<Result<ProductSummary[]>> Handle(ListProductsQuery request, CancellationToken cancellationToken)
    {
        var scope = await access.CategoriesAsync(cancellationToken);
        if (!scope.TryGetValue(out var categories))
            return scope.Errors[0];
        await using var snapshot = await context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.RepeatableRead, cancellationToken);
        var drafts = await (from draft in context.Drafts
                            join product in context.Products on new { draft.BrandId, Id = draft.ProductId }
                                equals new { product.BrandId, product.Id }
                            where draft.BrandId == access.BrandId && categories.Contains(product.Category)
                            orderby draft.UpdatedAt descending, draft.ProductId
                            select draft)
            .Skip(request.Offset).Take(request.Limit)
            .Include(draft => draft.Variants).Include(draft => draft.Tastes).Include(draft => draft.Tags)
            .AsSplitQuery().AsNoTracking().ToListAsync(cancellationToken);
        var ids = drafts.SelectMany(draft => draft.TermIds()).Distinct().ToArray();
        var retired = await context.Terms.AsNoTracking().Where(term => ids.Contains(term.Id) && term.Retired)
            .ToDictionaryAsync(term => term.Id, cancellationToken);
        var products = drafts.Select(draft => draft.ProductId).ToArray();
        var reviews = await context.ListingRevisions
            .Where(row => row.BrandId == access.BrandId && products.Contains(row.ProductId)
                && row.Status != RevisionStatus.Replaced)
            .GroupBy(row => row.ProductId)
            .Select(rows => new
            {
                rows.Key,
                Latest = rows.OrderByDescending(row => row.Number).Select(row => new ListingReviewResponse(
                    row.Id, row.Number, row.Status, row.ReviewCause, row.ReviewReason, row.DecisionReason)).First()
            })
            .ToDictionaryAsync(row => row.Key, row => row.Latest, cancellationToken);
        var published = reviews.Values.Where(row => row.Status == RevisionStatus.Published).Select(row => row.Id).ToArray();
        var live = (await context.Set<RevisionVariant>().AsNoTracking()
                .Where(row => row.BrandId == access.BrandId && products.Contains(row.ProductId)
                    && published.Contains(row.RevisionId))
                .Include(row => row.Offer).ToListAsync(cancellationToken))
            .ToLookup(row => row.ProductId, row => row.LiveAvailability);
        await snapshot.CommitAsync(cancellationToken);

        return drafts.Select(draft => new ProductSummary(draft.ProductId, draft.Attributes.Category, draft.Title,
            draft.Version, draft.UpdatedAt, ProductVariant.DeriveAvailability(
                live.Contains(draft.ProductId) ? live[draft.ProductId] : draft.Variants.Select(row => row.Availability)),
            draft.Missing(draft.TermIds().Where(retired.ContainsKey).Select(id => retired[id])),
            reviews.GetValueOrDefault(draft.ProductId))).ToArray();
    }
}

internal static class ListProductsEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("", async (int? offset, int? limit, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ListProductsQuery(offset ?? 0, limit ?? 20), cancellationToken))
                    .ToHttpResult(TypedResults.Ok))
            .Produces<ProductSummary[]>()
            .ProducesProblems(StatusCodes.Status400BadRequest)
            .WithName("ListProducts")
            .WithTags("Brand");
}
