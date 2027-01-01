using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.SendCampaign;
using Origin.Modules.Campaigns.Features.Shared;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.WithdrawCampaign;

/// <summary>Takes a request back to change it, which also ends an approval.</summary>
internal sealed record TakeBackCampaignCommand(Guid Id, int Version) : ICommand<Result<CampaignResponse>>;

/// <summary>Ends a request or a campaign for good.</summary>
internal sealed record CancelCampaignCommand(Guid Id, int Version) : ICommand<Result<CampaignResponse>>;

/// <summary>Both work while campaigns are off, so that a pause never traps a brand.</summary>
internal sealed class WithdrawCampaignHandler(
    CampaignsDbContext context, CampaignAccess access, CampaignReader reader, TimeProvider time)
    : ICommandHandler<TakeBackCampaignCommand, Result<CampaignResponse>>,
        ICommandHandler<CancelCampaignCommand, Result<CampaignResponse>>
{
    public Task<Result<CampaignResponse>> Handle(TakeBackCampaignCommand request, CancellationToken cancellationToken) =>
        ChangeAsync(request.Id, "campaign.taken_back",
            campaign => campaign.TakeBack(request.Version, time.GetUtcNow()), cancellationToken);

    public Task<Result<CampaignResponse>> Handle(CancelCampaignCommand request, CancellationToken cancellationToken) =>
        ChangeAsync(request.Id, "campaign.cancelled",
            campaign => campaign.Cancel(request.Version, time.GetUtcNow()), cancellationToken);

    private async Task<Result<CampaignResponse>> ChangeAsync(
        Guid id, string action, Func<Campaign, Result> change, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.LockAsync(access.BrandId, id, cancellationToken) is not { } campaign)
            return CampaignError.Unknown();
        var before = campaign.Status;
        var changed = change(campaign);
        if (changed.IsFailure)
            return Result<CampaignResponse>.Failure(changed.Errors);
        access.Audit(action, campaign, before);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await reader.DescribeAsync(campaign, cancellationToken);
    }
}

internal static class WithdrawCampaignEndpoints
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/{id:guid}/take-back",
                async (Guid id, SeenCampaign body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new TakeBackCampaignCommand(id, body.Version), cancellationToken))
                        .ToHttpResult(TypedResults.Ok))
            .Produces<CampaignResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("TakeBackCampaign")
            .WithTags("Brand");

        endpoints.MapPost("/{id:guid}/cancel",
                async (Guid id, SeenCampaign body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new CancelCampaignCommand(id, body.Version), cancellationToken))
                        .ToHttpResult(TypedResults.Ok))
            .Produces<CampaignResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("CancelCampaign")
            .WithTags("Brand");
    }
}
