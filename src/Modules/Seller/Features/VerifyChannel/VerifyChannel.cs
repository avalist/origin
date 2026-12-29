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

namespace Origin.Modules.Seller.Features.VerifyChannel;

/// <summary>
/// <c>Code</c> is what the operator found at the address, and <c>FoundAt</c> says where it was. The answer never tells
/// the right code.
/// </summary>
internal sealed record VerifyChannelCommand(string Code, string FoundAt) : ICommand<Result>
{
    [JsonIgnore]
    public Guid BrandId { get; init; }

    [JsonIgnore]
    public Guid ChannelId { get; init; }

    [JsonIgnore]
    public Guid CheckId { get; init; }
}

internal sealed class VerifyChannelValidator : AbstractValidator<VerifyChannelCommand>
{
    public VerifyChannelValidator()
    {
        RuleFor(command => command.Code).NotEmpty().WithErrorCode("code_required").WithMessage("Give the code.");
        RuleFor(command => command.FoundAt)
            .Must(value => value?.Trim().Length is >= 1 and <= VerificationLimits.Reason && !value.Any(char.IsControl))
            .WithErrorCode("found_at_invalid")
            .WithMessage($"Say where the code was, in at most {VerificationLimits.Reason} characters on one line.");
    }
}

internal sealed class VerifyChannelCommandHandler(
    SellerDbContext context, IActivityGate activities, IActorContext actor, RecoverySettings recovery,
    TimeProvider time)
    : ICommandHandler<VerifyChannelCommand, Result>
{
    public async Task<Result> Handle(VerifyChannelCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, request.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockBrandAsync(request.BrandId, cancellationToken);
        var found = await context.FindWaitingCheckAsync(
            request.BrandId, request.ChannelId, request.CheckId, cancellationToken);
        if (!found.TryGetValue(out var check))
            return Result.Failure(found.Errors);

        if (!check.HasCode(request.Code))
        {
            // Kept, although the check goes on waiting. The record does not hold what was entered.
            Audit(AuditOutcome.Failed);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ChannelError.CodeWrong();
        }

        // A waiting check is always of the current address, because a change of it cancels the check.
        var address = await context.Channels
            .Where(row => row.BrandId == request.BrandId && row.Id == request.ChannelId)
            .Select(row => row.Address).SingleAsync(cancellationToken);
        await context.LockAddressAsync(address, cancellationToken);
        var now = time.GetUtcNow();
        if (await context.VerifiedChannels(now).AnyAsync(
                row => row.Channel.Address == address && row.Channel.BrandId != request.BrandId, cancellationToken))
            return ChannelError.InUse();

        check.Verify(request.FoundAt, actor.AccountId!.Value, now);
        Audit(AuditOutcome.Success);
        context.AppendEvent(new ChannelDecided(check.ChannelId, check.AddressVersion, check.BrandId), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();

        void Audit(AuditOutcome outcome) => context.AuditByOperator(
            AuditActions.ChannelVerified, ChannelChanges.ChannelTarget(request.ChannelId), request.BrandId, actor, time,
            outcome: outcome);
    }
}

internal sealed class VerifyChannelEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{ChannelChanges.AdminCheckPath}/verify",
                async (Guid id, Guid channelId, Guid checkId, VerifyChannelCommand command, ISender sender,
                        CancellationToken cancellationToken) =>
                    (await sender.Send(
                        command with { BrandId = id, ChannelId = channelId, CheckId = checkId }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.VerificationDecide)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("VerifyChannel")
            .WithTags("Admin");
}
