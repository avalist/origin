using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.GetProduct;

internal sealed record GetProductQuery(Guid Id) : IQuery<Result<DraftResponse>>;

internal sealed class GetProductHandler(CatalogueDbContext context, ProductAccess access)
    : IQueryHandler<GetProductQuery, Result<DraftResponse>>
{
    public async Task<Result<DraftResponse>> Handle(GetProductQuery request, CancellationToken cancellationToken)
    {
        await using var snapshot = await context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.RepeatableRead, cancellationToken);
        var found = await access.FindAsync(request.Id, cancellationToken);
        if (!found.TryGetValue(out var draft))
            return found.Errors[0];

        await access.LoadSectionsAsync(draft, cancellationToken);
        var ids = draft.TermIds().ToArray();
        var retired = await context.Terms.AsNoTracking().Where(term => ids.Contains(term.Id) && term.Retired)
            .ToListAsync(cancellationToken);
        var latest = await access.FindLatestAsync(draft.ProductId, cancellationToken);
        await snapshot.CommitAsync(cancellationToken);
        return DraftResponse.From(
            draft, retired, latest, await access.IsRestrictedAsync(draft.ProductId, cancellationToken));
    }
}

internal static class GetProductEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetProductQuery(id), cancellationToken))
                    .ToHttpResult(TypedResults.Ok))
            .Produces<DraftResponse>()
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("GetProduct")
            .WithTags("Brand");
}
