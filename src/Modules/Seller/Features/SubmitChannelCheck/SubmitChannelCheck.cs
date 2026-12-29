using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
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

namespace Origin.Modules.Seller.Features.SubmitChannelCheck;

/// <summary>Says that the code is on the page, so that an operator can look.</summary>
internal sealed record SubmitChannelCheckCommand(Guid ChannelId) : ICommand<Result>;

internal sealed class SubmitChannelCheckCommandHandler(
    SellerDbContext context, IActivityGate activities, IBrandContext caller, IActorContext actor,
    RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<SubmitChannelCheckCommand, Result>
{
    public async Task<Result> Handle(SubmitChannelCheckCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var locked = await context.LockChannelAsync(caller, request.ChannelId, cancellationToken);
        if (!locked.TryGetValue(out var channel))
            return Result.Failure(locked.Errors);

        var check = await context.FindCheckInProgressAsync(channel, cancellationToken);
        if (check?.Status != ChannelCheckStatus.Open)
            return ChannelError.CheckChanged();

        var now = time.GetUtcNow();
        check.Submit(now);
        context.AuditByOwner(AuditActions.ChannelCheckSubmitted, channel.ToAuditTarget(), caller, actor, time);
        context.AppendEvent(
            new ChannelSubmitted(channel.Id, channel.AddressVersion, channel.BrandId, now), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class SubmitChannelCheckEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{ChannelChanges.Path}/{{id:guid}}/checks/submit",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new SubmitChannelCheckCommand(id), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound,
                StatusCodes.Status409Conflict)
            .WithName("SubmitChannelCheck")
            .WithTags("Brand");
}
