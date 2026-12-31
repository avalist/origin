using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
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

/// <summary>The channel keeps its ID. The new address is live at once, unless a rule puts it into review.</summary>
internal sealed class ChangeChannelCommandHandler(
    SellerDbContext context, IActivityGate activities, IBrandContext caller, IActorContext actor,
    RecoverySettings recovery, TimeProvider time)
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
        // Saving without a change must not start a review.
        if (address == channel.Address)
            return Result.Success();

        var wasInReview = channel.Status == ChannelStatus.Review;
        var use = await context.LockAddressUseAsync(caller.BrandId, address, cancellationToken);
        channel.ChangeAddress(address, use, time.GetUtcNow());
        if (channel.Status == ChannelStatus.Review)
        {
            context.KeepOpenReview(channel, use);
            // Operators know already that a channel in review waits for them.
            if (!wasInReview)
                context.AppendEvent(channel.ToSubmitted(), recovery, time);
        }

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
