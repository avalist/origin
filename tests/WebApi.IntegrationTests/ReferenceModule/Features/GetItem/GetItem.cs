using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.WebApi.IntegrationTests.ReferenceModule.Infrastructure;

namespace Origin.WebApi.IntegrationTests.ReferenceModule.Features.GetItem;

internal sealed record GetItemQuery(Guid Id) : IQuery<Result<ItemResponse>>;

internal sealed record ItemResponse(Guid Id, string Name, int Quantity);

internal sealed class GetItemHandler(ReferenceDbContext context) : IQueryHandler<GetItemQuery, Result<ItemResponse>>
{
    public async Task<Result<ItemResponse>> Handle(GetItemQuery request, CancellationToken cancellationToken)
    {
        var item = await context.Items.AsNoTracking()
            .Where(row => row.Id == request.Id)
            .Select(row => new ItemResponse(row.Id, row.Name, row.Quantity))
            .SingleOrDefaultAsync(cancellationToken);

        return item is null ? Error.NotFound("item_not_found", "The item does not exist") : item;
    }
}

internal sealed class GetItemEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/reference/items/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            (await sender.Send(new GetItemQuery(id), cancellationToken)).ToHttpResult(item => TypedResults.Ok(item)))
            .Produces<ItemResponse>()
            .ProducesProblems(StatusCodes.Status404NotFound);
}
