using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.Shared;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.SendCampaign;

/// <summary><c>Version</c> is the one that the owner saw.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record SeenCampaign([property: JsonRequired] int Version);

internal sealed record SendCampaignCommand(Guid Id, int Version) : ICommand<Result<CampaignResponse>>;

internal sealed class SendCampaignHandler(CampaignsDbContext context, CampaignAccess access, ShownParts parts,
    CampaignReader reader, CampaignSettings settings, RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<SendCampaignCommand, Result<CampaignResponse>>
{
    public async Task<Result<CampaignResponse>> Handle(SendCampaignCommand request, CancellationToken cancellationToken)
    {
        var open = await access.CheckOpenAsync(cancellationToken);
        if (open.IsFailure)
            return Result<CampaignResponse>.Failure(open.Errors);

        // Asked before the lock, like saving. The version says that the content is still the same under the lock.
        var now = time.GetUtcNow();
        if (await context.ReadAsync(access.BrandId, request.Id, cancellationToken) is not { } copy)
            return CampaignError.Unknown();
        var season = await context.ReadSeasonAsync(copy.SeasonId, cancellationToken);
        var allowed = copy.CheckSend(request.Version, season, settings, now);
        if (allowed.IsFailure)
            return Result<CampaignResponse>.Failure(allowed.Errors);
        var shown = await parts.FindAsync(access.BrandId, copy.ReadContent(), cancellationToken);
        allowed = shown.Check(copy.ReadContent());
        if (allowed.IsFailure)
            return Result<CampaignResponse>.Failure(allowed.Errors);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // All of the brand, so that requests sent at the same moment count each other.
        await context.LockAllAsync(access.BrandId, cancellationToken);
        if (await context.LockAsync(access.BrandId, request.Id, cancellationToken) is not { } campaign)
            return CampaignError.Unknown();
        allowed = campaign.CheckSend(request.Version, season, settings, now);
        if (allowed.IsFailure)
            return Result<CampaignResponse>.Failure(allowed.Errors);
        if (await context.CountOpenAsync(access.BrandId, now, cancellationToken) >= settings.OpenLimit)
            return CampaignError.Limit();

        var before = campaign.Status;
        campaign.Send(shown.Image?.Alt, now);
        access.Audit("campaign.sent", campaign, before);
        context.AppendEvent(new CampaignSubmitted(campaign.Id, campaign.Version, campaign.BrandId, now), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await reader.DescribeAsync(campaign, cancellationToken);
    }
}

internal static class SendCampaignEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/{id:guid}/send",
                async (Guid id, SeenCampaign body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new SendCampaignCommand(id, body.Version), cancellationToken))
                        .ToHttpResult(TypedResults.Ok))
            .Produces<CampaignResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("SendCampaign")
            .WithTags("Brand");
}
