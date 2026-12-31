using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Marketing;
using Origin.BuildingBlocks.Modules;

namespace Origin.WebApi.IntegrationTests.ReferenceModule.Features.CountFacts;

/// <summary>Stand-ins for the pages, redirects, favorites and follows that will be counted. None exists yet.</summary>
internal sealed class CountFactsEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        var brand = endpoints.MapGroup("/reference/marketing/{brandId:guid}");
        brand.MapPost("/view", async (Guid brandId, Guid? productId, Guid? consumerId, [FromServices] IMarketingCounts counts) =>
        {
            await counts.ViewedAsync(brandId, productId, consumerId);
            return TypedResults.NoContent();
        });
        brand.MapPost("/click", async (Guid brandId, Guid? productId, Guid? consumerId, [FromServices] IMarketingCounts counts) =>
        {
            await counts.ClickedOutAsync(brandId, productId, consumerId);
            return TypedResults.NoContent();
        });
        brand.MapPost("/favorite", async (Guid brandId, Guid productId, Guid consumerId, [FromServices] IMarketingCounts counts) =>
        {
            await counts.FavoritedAsync(brandId, productId, consumerId);
            return TypedResults.NoContent();
        });
        brand.MapPost("/follow", async (Guid brandId, Guid consumerId, [FromServices] IMarketingCounts counts) =>
        {
            await counts.FollowedAsync(brandId, consumerId);
            return TypedResults.NoContent();
        });
    }
}
