using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.Shared;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.CreateCampaign;

/// <summary>An unfinished request can be saved. <c>Type</c> cannot change afterwards.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record CampaignCreation(
    [property: JsonRequired] string Type, Guid[]? ProductIds = null, string? Text = null, Guid? ImageId = null,
    DateOnly? FirstDay = null, int? Days = null) : ICampaignContentInput;

internal sealed record CreateCampaignCommand(string Type, CampaignContent Content) : ICommand<Result<CampaignResponse>>;

internal sealed class CreateCampaignHandler(CampaignsDbContext context, CampaignAccess access, ShownParts parts,
    CampaignReader reader, CampaignSettings settings, TimeProvider time)
    : ICommandHandler<CreateCampaignCommand, Result<CampaignResponse>>
{
    public async Task<Result<CampaignResponse>> Handle(CreateCampaignCommand request, CancellationToken cancellationToken)
    {
        var open = await access.CheckOpenAsync(cancellationToken);
        if (open.IsFailure)
            return Result<CampaignResponse>.Failure(open.Errors);
        var created = Campaign.Create(access.BrandId, request.Type, request.Content, settings, time.GetUtcNow());
        if (!created.TryGetValue(out var campaign))
            return Result<CampaignResponse>.Failure(created.Errors);
        var shown = (await parts.FindAsync(access.BrandId, campaign.ReadContent(), cancellationToken)).Check(campaign.ReadContent());
        if (shown.IsFailure)
            return Result<CampaignResponse>.Failure(shown.Errors);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockAllAsync(access.BrandId, cancellationToken);
        var drafts = await context.Campaigns.CountAsync(
            row => row.BrandId == access.BrandId && row.Status == CampaignStatus.Draft, cancellationToken);
        if (drafts >= Campaign.DraftLimit)
            return CampaignError.DraftLimit();
        context.Add(campaign);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await reader.DescribeAsync(campaign, cancellationToken);
    }
}

internal static class CreateCampaignEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("", async (CampaignCreation body, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new CreateCampaignCommand(body.Type, body.ToContent()), cancellationToken)).ToHttpResult(
                    campaign => TypedResults.Created($"/api/v1/brand/campaigns/{campaign.Id}", campaign)))
            .Produces<CampaignResponse>(StatusCodes.Status201Created)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict)
            .WithName("CreateCampaign")
            .WithTags("Brand");
}
