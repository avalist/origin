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
/// <c>ReviewStatus</c> is that of the latest submitted version. An earlier version can still have a valid approval.
/// </summary>
internal sealed record ProductSummary(Guid Id, string Category, string Title, int Version, DateTimeOffset UpdatedAt,
    string? Availability, string[] Missing, string? ReviewStatus, bool HasValidApproval);

internal sealed record ListProductsQuery(int Offset, int Limit) : IQuery<Result<ProductSummary[]>>;

internal sealed class ListProductsValidator : AbstractValidator<ListProductsQuery>
{
    public ListProductsValidator()
    {
        RuleFor(row => row.Offset).GreaterThanOrEqualTo(0).WithErrorCode("offset_invalid").WithMessage("Use a nonnegative offset.");
        RuleFor(row => row.Limit).InclusiveBetween(1, 100).WithErrorCode("limit_invalid").WithMessage("Request 1 to 100 drafts.");
    }
}

internal sealed class ListProductsHandler(CatalogueDbContext context, ProductAccess access, TimeProvider time)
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
        var now = time.GetUtcNow();
        // Every brand and category here is approved now, so only the approval of the version itself is left to check.
        var reviews = await context.ListingRevisions
            .Where(row => row.BrandId == access.BrandId && products.Contains(row.ProductId))
            .GroupBy(row => row.ProductId)
            .Select(rows => new
            {
                rows.Key,
                rows.OrderByDescending(row => row.Number).First().Status,
                HasValidApproval = rows.Any(row => row.Approval != null && row.Approval.EndedAt == null
                    && row.Approval.ValidUntil > now)
            })
            .ToDictionaryAsync(row => row.Key, cancellationToken);
        await snapshot.CommitAsync(cancellationToken);

        return drafts.Select(draft => new ProductSummary(draft.ProductId, draft.Attributes.Category, draft.Title,
            draft.Version, draft.UpdatedAt, ProductVariant.DeriveAvailability(draft.Variants.Select(row => row.Availability)),
            draft.Missing(draft.TermIds().Where(retired.ContainsKey).Select(id => retired[id])),
            reviews.GetValueOrDefault(draft.ProductId)?.Status,
            reviews.GetValueOrDefault(draft.ProductId)?.HasValidApproval ?? false)).ToArray();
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
