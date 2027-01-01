using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.PublicProduct;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.ListRelatedProducts;

/// <summary>
/// Products of all brands that can be bought now and resemble the one of the page. It is apart from the product page, so
/// that the page does not wait for it or fail with it, and it does not count as a view.
/// </summary>
internal sealed record ListRelatedProductsQuery(string Slug, Guid ProductId) : IQuery<Result<RelatedProductsResponse>>;

/// <param name="Items">The most similar first. Empty if nothing resembles the product.</param>
internal sealed record RelatedProductsResponse(IReadOnlyList<DiscoveredProductCard> Items);

internal sealed class ListRelatedProductsHandler(
    CatalogueDbContext context, IShopAddresses addresses, PublicProducts shownProducts, DiscoverableProducts products)
    : IQueryHandler<ListRelatedProductsQuery, Result<RelatedProductsResponse>>
{
    private const int Limit = 4;

    /// <summary>Also for the brand of the page.</summary>
    private const int LimitPerBrand = 2;

    public async Task<Result<RelatedProductsResponse>> Handle(
        ListRelatedProductsQuery request, CancellationToken cancellationToken)
    {
        if (await addresses.FindBrandAsync(request.Slug, cancellationToken) is not { } brandId
            || await shownProducts.FindAsync(brandId, request.ProductId, cancellationToken) is not { Content: var content })
            return PublicPageError.Unknown();

        var tastes = content.Terms.Where(term => term.Field == "taste").Select(term => term.Id).ToHashSet();
        var wanted = content.Terms.Where(term => term.Field is "taste" or "tag").Select(term => term.Id).ToArray();

        await using var snapshot = await products.ReadAsync(cancellationToken);
        // Counted here, because counting in the query for the products reads the terms of each one by one.
        var shared = (await context.Set<RevisionTerm>().Where(used => wanted.Contains(used.TermId))
                .Select(used => new { used.RevisionId, used.TermId }).ToListAsync(cancellationToken))
            .ToLookup(used => used.RevisionId, used => tastes.Contains(used.TermId));
        var buyable = await snapshot.Products(content.Category)
            .Where(row => row.Product.Id != request.ProductId && row.Lowest != null)
            .Select(row => new
            {
                row.Product.Id, row.Product.BrandId, row.Product.FirstPublishedAt, RevisionId = row.Revision.Id,
                SameMainTaste = row.Revision.PrimaryTaste == content.PrimaryTaste
            })
            .ToListAsync(cancellationToken);
        var similar = buyable.Where(row => shared.Contains(row.RevisionId)).Select(row => new
        {
            row.Id, row.BrandId, row.FirstPublishedAt, row.SameMainTaste,
            Tastes = shared[row.RevisionId].Count(isTaste => isTaste), Tags = shared[row.RevisionId].Count(isTaste => !isTaste)
        });

        // Which two of a brand count depends on the order of all of them.
        var ordered = similar
            .OrderByDescending(row => row.SameMainTaste).ThenByDescending(row => row.Tastes).ThenByDescending(row => row.Tags)
            .ThenByDescending(row => row.FirstPublishedAt).ThenBy(row => row.Id).ToList();
        var allowed = ordered.GroupBy(row => row.BrandId).SelectMany(brand => brand.Take(LimitPerBrand)).ToHashSet();
        var chosen = ordered.Where(allowed.Contains).Take(Limit);
        return new RelatedProductsResponse(
            await snapshot.FindCardsAsync([.. chosen.Select(row => (row.Id, row.FirstPublishedAt))], cancellationToken));
    }
}

internal static class ListRelatedProductsEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/public/shops/{slug}/products/{productId:guid}/related",
                async (string slug, Guid productId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new ListRelatedProductsQuery(slug, productId), cancellationToken))
                        .ToHttpResult(TypedResults.Ok))
            .AllowAnonymous()
            .Produces<RelatedProductsResponse>()
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("ListRelatedProducts")
            .WithTags("Public");
}
