using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.GetRevision;

internal sealed record GetRevisionQuery(Guid ProductId, Guid RevisionId) : IQuery<Result<ListingContentResponse>>;

internal sealed class GetRevisionHandler(CatalogueDbContext context, ProductAccess access, TimeProvider time)
    : IQueryHandler<GetRevisionQuery, Result<ListingContentResponse>>
{
    public async Task<Result<ListingContentResponse>> Handle(GetRevisionQuery request, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(request.ProductId, cancellationToken);
        if (found.IsFailure)
            return found.Errors[0];
        var content = await context.FindContentAsync(access.BrandId, request.ProductId, request.RevisionId,
            brandIsEligible: true, time.GetUtcNow(), cancellationToken);
        return content is null ? ListingError.Unknown() : content;
    }
}

internal static class GetRevisionEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/{id:guid}/revisions/{revisionId:guid}",
                async (Guid id, Guid revisionId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new GetRevisionQuery(id, revisionId), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<ListingContentResponse>()
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("GetListingRevision")
            .WithTags("Brand");
}
