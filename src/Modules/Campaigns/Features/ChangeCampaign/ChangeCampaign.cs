using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.Shared;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.ChangeCampaign;

/// <summary>Replaces the whole content. <c>Version</c> is the one that the owner saw.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record CampaignReplacement(
    [property: JsonRequired] int Version, Guid[]? ProductIds = null, string? Text = null, Guid? ImageId = null,
    DateOnly? FirstDay = null, int? Days = null) : ICampaignContentInput;

internal sealed record ChangeCampaignCommand(Guid Id, int Version, CampaignContent Content)
    : ICommand<Result<CampaignResponse>>;

internal sealed class ChangeCampaignHandler(CampaignsDbContext context, CampaignAccess access, ShownParts parts,
    CampaignReader reader, CampaignSettings settings, TimeProvider time)
    : ICommandHandler<ChangeCampaignCommand, Result<CampaignResponse>>
{
    public async Task<Result<CampaignResponse>> Handle(ChangeCampaignCommand request, CancellationToken cancellationToken)
    {
        var open = await access.CheckOpenAsync(cancellationToken);
        if (open.IsFailure)
            return Result<CampaignResponse>.Failure(open.Errors);

        // Other modules are asked before the lock, so that a change does not wait for a second database connection while
        // it holds one.
        var now = time.GetUtcNow();
        if (await context.ReadAsync(access.BrandId, request.Id, cancellationToken) is not { } copy)
            return CampaignError.Unknown();
        var allowed = copy.Change(request.Version, request.Content, settings, now);
        if (allowed.IsSuccess)
            allowed = (await parts.FindAsync(access.BrandId, copy.ReadContent(), cancellationToken)).Check(copy.ReadContent());
        if (allowed.IsFailure)
            return Result<CampaignResponse>.Failure(allowed.Errors);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.LockAsync(access.BrandId, request.Id, cancellationToken) is not { } campaign)
            return CampaignError.Unknown();
        var changed = campaign.Change(request.Version, request.Content, settings, now);
        if (changed.IsFailure)
            return Result<CampaignResponse>.Failure(changed.Errors);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await reader.DescribeAsync(campaign, cancellationToken);
    }
}

internal static class ChangeCampaignEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut("/{id:guid}",
                async (Guid id, CampaignReplacement body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new ChangeCampaignCommand(id, body.Version, body.ToContent()), cancellationToken))
                        .ToHttpResult(TypedResults.Ok))
            .Produces<CampaignResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("ChangeCampaign")
            .WithTags("Brand");
}
