using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.Shared;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.DeleteCampaign;

internal sealed record DeleteCampaignCommand(Guid Id, int Version) : ICommand<Result>;

/// <summary>Only for a request that was never sent. It works while campaigns are off.</summary>
internal sealed class DeleteCampaignHandler(CampaignsDbContext context, CampaignAccess access)
    : ICommandHandler<DeleteCampaignCommand, Result>
{
    public async Task<Result> Handle(DeleteCampaignCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.LockAsync(access.BrandId, request.Id, cancellationToken) is not { } campaign)
            return CampaignError.Unknown();
        if (campaign.CheckDelete(request.Version) is { } refusal)
            return refusal;
        context.Remove(campaign);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal static class DeleteCampaignEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapDelete("/{id:guid}",
                async (Guid id, int version, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new DeleteCampaignCommand(id, version), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("DeleteCampaign")
            .WithTags("Brand");
}
