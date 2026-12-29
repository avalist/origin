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

internal sealed record ProductSummary(Guid Id, string Category, string Title, int Version, DateTimeOffset UpdatedAt, string? Availability);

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
        return await (from draft in context.Drafts
                      join product in context.Products on new { draft.BrandId, Id = draft.ProductId }
                          equals new { product.BrandId, product.Id }
                      where draft.BrandId == access.BrandId && categories.Contains(product.Category)
                      orderby draft.UpdatedAt descending, draft.ProductId
                      select new ProductSummary(product.Id, product.Category, draft.Title, draft.Version, draft.UpdatedAt,
                          ProductVariant.DeriveAvailability(draft.Variants.Select(row => row.Availability).ToArray())))
            .Skip(request.Offset).Take(request.Limit).ToArrayAsync(cancellationToken);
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
