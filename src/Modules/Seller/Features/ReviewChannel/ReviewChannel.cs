using System.Text.Json.Serialization;
using FluentValidation;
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

namespace Origin.Modules.Seller.Features.ReviewChannel;

/// <summary>
/// Hides a live channel until an operator passes it. The owner sees <c>Reason</c>. <c>Version</c> is the one that the
/// operator saw.
/// </summary>
internal sealed record ReviewChannelCommand(int Version, string Reason) : ICommand<Result>
{
    [JsonIgnore]
    public Guid BrandId { get; init; }

    [JsonIgnore]
    public Guid ChannelId { get; init; }
}

internal sealed class ReviewChannelValidator : AbstractValidator<ReviewChannelCommand>
{
    public ReviewChannelValidator() => RuleFor(command => command.Reason).OwnerReason();
}

/// <summary>Does not ask whether onboarding is allowed, so that a pause never keeps a channel up.</summary>
internal sealed class ReviewChannelCommandHandler(
    SellerDbContext context, IActorContext actor, RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<ReviewChannelCommand, Result>
{
    public async Task<Result> Handle(ReviewChannelCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockBrandAsync(request.BrandId, cancellationToken);
        var channel = await context.FindChannelAsync(request.BrandId, request.ChannelId, cancellationToken);
        if (channel is null)
            return ChannelError.Unknown();
        var started = channel.StartReview(request.Version, request.Reason, actor.AccountId!.Value, time.GetUtcNow());
        if (started.IsFailure)
            return started;

        // Another channel of the brand with the same address can have opened one already.
        if (!await context.HasOpenReviewAsync(channel.BrandId, channel.Address, cancellationToken))
            context.Add(new ChannelOpenReview(channel.BrandId, channel.Address));
        context.AuditByOperator(
            AuditActions.ChannelReviewStarted, channel.ToAuditTarget(), request.BrandId, actor, time);
        context.AppendEvent(channel.ToDecided(), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class ReviewChannelEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{ChannelChanges.AdminPath}/review",
                async (Guid id, Guid channelId, ReviewChannelCommand command, ISender sender,
                        CancellationToken cancellationToken) =>
                    (await sender.Send(command with { BrandId = id, ChannelId = channelId }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.VerificationDecide)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("ReviewChannel")
            .WithTags("Admin");
}
