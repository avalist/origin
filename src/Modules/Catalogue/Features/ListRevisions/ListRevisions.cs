using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Features.Shared;

namespace Origin.Modules.Catalogue.Features.ListRevisions;

internal sealed record ListRevisionsQuery(Guid ProductId) : IQuery<Result<ListingRevisionResponse[]>>;

internal sealed class ListRevisionsHandler(ProductAccess access, TimeProvider time)
    : IQueryHandler<ListRevisionsQuery, Result<ListingRevisionResponse[]>>
{
    public async Task<Result<ListingRevisionResponse[]>> Handle(ListRevisionsQuery request, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(request.ProductId, cancellationToken);
        if (found.IsFailure)
            return found.Errors[0];
        var rows = await access.Revisions(request.ProductId).AsNoTracking()
            .OrderByDescending(row => row.Number).Select(RevisionRow.Of).ToListAsync(cancellationToken);
        var now = time.GetUtcNow();
        return rows.Select(row => row.ToResponse(now, brandIsEligible: true)).ToArray();
    }
}

internal static class ListRevisionsEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/{id:guid}/revisions", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ListRevisionsQuery(id), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<ListingRevisionResponse[]>()
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("ListListingRevisions")
            .WithTags("Brand");
}
