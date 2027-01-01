using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.Shared;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.GetCampaign;

internal sealed record GetCampaignQuery(Guid Id) : IQuery<Result<CampaignResponse>>;

internal sealed class GetCampaignHandler(CampaignsDbContext context, CampaignAccess access, CampaignReader reader)
    : IQueryHandler<GetCampaignQuery, Result<CampaignResponse>>
{
    public async Task<Result<CampaignResponse>> Handle(GetCampaignQuery request, CancellationToken cancellationToken) =>
        await context.ReadAsync(access.BrandId, request.Id, cancellationToken) is { } campaign
            ? await reader.DescribeAsync(campaign, cancellationToken)
            : CampaignError.Unknown();
}

internal static class GetCampaignEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetCampaignQuery(id), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<CampaignResponse>()
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("GetCampaign")
            .WithTags("Brand");
}
