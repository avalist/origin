using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.GetProductOptions;

internal sealed record ProductOptions(string[] Categories, TaxonomyTermResponse[] Terms, bool CanCreate);

internal sealed record GetProductOptionsQuery() : IQuery<Result<ProductOptions>>;

internal sealed class GetProductOptionsHandler(CatalogueDbContext context, ProductAccess access)
    : IQueryHandler<GetProductOptionsQuery, Result<ProductOptions>>
{
    public async Task<Result<ProductOptions>> Handle(GetProductOptionsQuery request, CancellationToken cancellationToken)
    {
        var scope = await access.CategoriesAsync(cancellationToken);
        if (!scope.TryGetValue(out var categories))
            return scope.Errors[0];
        var terms = await context.Terms.AsNoTracking()
            .Where(term => categories.Contains(term.Category) && !term.Retired)
            .OrderBy(term => term.Category).ThenBy(term => term.Field).ThenBy(term => term.Code)
            .ToArrayAsync(cancellationToken);
        return new ProductOptions(categories, [.. terms.Select(TaxonomyTermResponse.From)], categories.Length > 0);
    }
}

internal static class GetProductOptionsEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/options", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetProductOptionsQuery(), cancellationToken))
                    .ToHttpResult(TypedResults.Ok))
            .Produces<ProductOptions>()
            .WithName("GetProductOptions")
            .WithTags("Brand");
}
