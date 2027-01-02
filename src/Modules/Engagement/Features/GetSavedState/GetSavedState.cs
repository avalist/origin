using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Engagement.Features.Shared;
using Origin.Modules.Engagement.Infrastructure.Persistence;

namespace Origin.Modules.Engagement.Features.GetSavedState;

/// <summary>What the buttons on a page of this brand, or of one product, have to offer.</summary>
internal sealed record GetSavedStateQuery(Guid BrandId, Guid? ProductId) : IQuery<Result<SavedStateResponse>>;

/// <param name="IsFavorite">False if no product was named.</param>
internal sealed record SavedStateResponse(bool Follows, bool IsFavorite);

internal sealed class GetSavedStateHandler(EngagementDbContext context, IConsumerContext consumers)
    : IQueryHandler<GetSavedStateQuery, Result<SavedStateResponse>>
{
    public async Task<Result<SavedStateResponse>> Handle(GetSavedStateQuery request, CancellationToken cancellationToken)
    {
        var consumerId = await consumers.GetIdAsync(cancellationToken);
        return new SavedStateResponse(
            await context.Follows.AnyAsync(
                row => row.ConsumerId == consumerId && row.BrandId == request.BrandId, cancellationToken),
            request.ProductId is { } productId && await context.Favorites.AnyAsync(
                row => row.ConsumerId == consumerId && row.ProductId == productId, cancellationToken));
    }
}

internal sealed class GetSavedStateEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet($"{SavedEndpoints.Path}/saved/state",
                async (Guid brandId, Guid? productId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new GetSavedStateQuery(brandId, productId), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .RequireConsumer()
            .Produces<SavedStateResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized)
            .WithName("GetSavedState")
            .WithTags(SavedEndpoints.Tag);
}
