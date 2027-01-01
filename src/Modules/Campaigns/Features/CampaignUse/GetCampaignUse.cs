using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.CampaignUse;

/// <summary>Asked before a new version of a product is published.</summary>
internal sealed record GetCampaignUseQuery(Guid ProductId) : IQuery<Result<CampaignUseResponse>>;

/// <summary>
/// <c>StopsCampaign</c> says whether an approved campaign of the brand that is not over has this product. Staff learn
/// nothing else about a campaign, so an unknown product also gets false.
/// </summary>
internal sealed record CampaignUseResponse(bool StopsCampaign);

internal sealed class GetCampaignUseHandler(CampaignsDbContext context, IBrandContext caller, TimeProvider time)
    : IQueryHandler<GetCampaignUseQuery, Result<CampaignUseResponse>>
{
    public async Task<Result<CampaignUseResponse>> Handle(GetCampaignUseQuery request, CancellationToken cancellationToken) =>
        new CampaignUseResponse((await context.ListNotOverAsync(
            caller.BrandId, request.ProductId, time.GetUtcNow(), cancellationToken)).Count > 0);
}

internal static class GetCampaignUseEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/brand/products/{productId:guid}/campaign-use",
                async (Guid productId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new GetCampaignUseQuery(productId), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .RequireBrandRight(BrandRights.ProductsManage)
            .Produces<CampaignUseResponse>()
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("GetCampaignUse")
            .WithTags("Brand");
}
