using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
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

namespace Origin.Modules.Seller.Features.WithdrawChannel;

/// <summary>Ends the verification at once. The owner sees the reason. A check in progress is not affected.</summary>
internal sealed record WithdrawChannelCommand(string Reason) : ICommand<Result>
{
    [JsonIgnore]
    public Guid BrandId { get; init; }

    [JsonIgnore]
    public Guid ChannelId { get; init; }
}

internal sealed class WithdrawChannelValidator : AbstractValidator<WithdrawChannelCommand>
{
    public WithdrawChannelValidator() => RuleFor(command => command.Reason).OwnerReason();
}

/// <summary>Does not ask whether onboarding is allowed, so that a pause never keeps a verification in force.</summary>
internal sealed class WithdrawChannelCommandHandler(
    SellerDbContext context, IActorContext actor, RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<WithdrawChannelCommand, Result>
{
    public async Task<Result> Handle(WithdrawChannelCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockBrandAsync(request.BrandId, cancellationToken);
        var channel = await context.FindChannelAsync(request.BrandId, request.ChannelId, cancellationToken);
        if (channel is null)
            return ChannelError.Unknown();

        // All that count, or an earlier verification would take the place of the one that ends.
        var now = time.GetUtcNow();
        var checks = await context.VerifiedChannels(now)
            .Where(row => row.Channel.BrandId == request.BrandId && row.Channel.Id == request.ChannelId)
            .Select(row => row.Check).ToListAsync(cancellationToken);
        if (checks.Count == 0)
            return ChannelError.CheckChanged();

        foreach (var check in checks)
            check.Withdraw(request.Reason, actor.AccountId!.Value, now);
        context.AuditByOperator(
            AuditActions.ChannelWithdrawn, channel.ToAuditTarget(), request.BrandId, actor, time);
        // One event, however many verifications ended.
        context.AppendEvent(new ChannelDecided(channel.Id, channel.AddressVersion, channel.BrandId), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class WithdrawChannelEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{ChannelChanges.AdminPath}/withdraw",
                async (Guid id, Guid channelId, WithdrawChannelCommand command, ISender sender,
                        CancellationToken cancellationToken) =>
                    (await sender.Send(command with { BrandId = id, ChannelId = channelId }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.VerificationDecide)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("WithdrawChannel")
            .WithTags("Admin");
}
