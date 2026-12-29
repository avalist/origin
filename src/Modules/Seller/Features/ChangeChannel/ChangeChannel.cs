using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.ChangeChannel;

/// <summary>The type stays, because another type is another channel.</summary>
internal sealed record ChangeChannelCommand(string Address) : ICommand<Result>
{
    [JsonIgnore]
    public Guid ChannelId { get; init; }
}

/// <summary>Another address ends the verification and any check in progress.</summary>
internal sealed class ChangeChannelCommandHandler(
    SellerDbContext context, IActivityGate activities, IBrandContext caller, IActorContext actor, TimeProvider time)
    : ICommandHandler<ChangeChannelCommand, Result>
{
    public async Task<Result> Handle(ChangeChannelCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var locked = await context.LockChannelAsync(caller, request.ChannelId, cancellationToken);
        if (!locked.TryGetValue(out var channel))
            return Result.Failure(locked.Errors);

        var normalized = ChannelAddress.Normalize(channel.Type, request.Address);
        if (!normalized.TryGetValue(out var address))
            return Result.Failure(normalized.Errors);
        // Saving without a change must not cost the verification.
        if (address == channel.Address)
            return Result.Success();

        (await context.FindCheckInProgressAsync(channel, cancellationToken))?.Cancel();
        channel.ChangeAddress(address);
        context.AuditByOwner(AuditActions.ChannelChanged, channel.ToAuditTarget(), caller, actor, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class ChangeChannelEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut($"{ChannelChanges.Path}/{{id:guid}}",
                async (Guid id, ChangeChannelCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command with { ChannelId = id }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("ChangeChannel")
            .WithTags("Brand");
}
