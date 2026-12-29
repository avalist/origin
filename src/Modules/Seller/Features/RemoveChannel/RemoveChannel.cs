using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.RemoveChannel;

/// <summary>The channel stops counting at once. Works while onboarding is paused.</summary>
internal sealed record RemoveChannelCommand(Guid ChannelId) : ICommand<Result>;

internal sealed class RemoveChannelCommandHandler(
    SellerDbContext context, IBrandContext caller, IActorContext actor, TimeProvider time)
    : ICommandHandler<RemoveChannelCommand, Result>
{
    public async Task<Result> Handle(RemoveChannelCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var locked = await context.LockChannelAsync(caller, request.ChannelId, cancellationToken);
        if (!locked.TryGetValue(out var channel))
            return Result.Failure(locked.Errors);

        (await context.FindCheckInProgressAsync(channel, cancellationToken))?.Cancel();
        channel.Remove(time.GetUtcNow());
        context.AuditByOwner(AuditActions.ChannelRemoved, channel.ToAuditTarget(), caller, actor, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class RemoveChannelEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapDelete($"{ChannelChanges.Path}/{{id:guid}}",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new RemoveChannelCommand(id), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("RemoveChannel")
            .WithTags("Brand");
}
