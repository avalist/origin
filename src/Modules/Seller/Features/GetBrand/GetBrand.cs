using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.GetBrand;

internal sealed record GetBrandQuery(Guid Id) : IQuery<Result<BrandResponse>>;

internal sealed class GetBrandQueryHandler(SellerDbContext context, TimeProvider time)
    : IQueryHandler<GetBrandQuery, Result<BrandResponse>>
{
    public async Task<Result<BrandResponse>> Handle(GetBrandQuery request, CancellationToken cancellationToken)
    {
        var brand = await context.Brands.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == request.Id, cancellationToken);
        if (brand is null)
            return BrandError.Unknown();

        return (await context.ToResponsesAsync([brand], time.GetUtcNow(), cancellationToken))[0];
    }
}

internal sealed class GetBrandEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet($"{BrandResponses.Path}/{{id:guid}}",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new GetBrandQuery(id), cancellationToken))
                        .ToHttpResult(brand => TypedResults.Ok(brand)))
            .RequirePermission(Permissions.BrandRead)
            .Produces<BrandResponse>()
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("GetBrand")
            .WithTags("Admin");
}
