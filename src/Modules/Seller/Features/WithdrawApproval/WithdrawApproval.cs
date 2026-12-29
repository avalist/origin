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

namespace Origin.Modules.Seller.Features.WithdrawApproval;

/// <summary>Ends the approval at once. The owner sees the reason. A submission that waits is not affected.</summary>
internal sealed record WithdrawApprovalCommand(string Reason) : ICommand<Result>
{
    [JsonIgnore]
    public Guid BrandId { get; init; }
}

internal sealed class WithdrawApprovalValidator : AbstractValidator<WithdrawApprovalCommand>
{
    public WithdrawApprovalValidator() => RuleFor(command => command.Reason).OwnerReason();
}

/// <summary>Does not ask whether onboarding is allowed, so that a pause never keeps an approval in force.</summary>
internal sealed class WithdrawApprovalCommandHandler(
    SellerDbContext context, IActorContext actor, RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<WithdrawApprovalCommand, Result>
{
    public async Task<Result> Handle(WithdrawApprovalCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockBrandAsync(request.BrandId, cancellationToken))
            return BrandError.Unknown();

        var now = time.GetUtcNow();
        var approval = await context.Approvals.Where(Approval.CountsAt(now))
            .SingleOrDefaultAsync(row => row.BrandId == request.BrandId, cancellationToken);
        if (approval is null)
            return ApprovalError.NotApproved();

        approval.Withdraw(request.Reason, actor.AccountId!.Value, now);
        context.AuditByOperator(
            AuditActions.VerificationWithdrawn, new AuditTarget("approval", approval.Id.ToString()), request.BrandId,
            actor, time);
        // An approval is withdrawn once, so it has no versions.
        context.AppendEvent(new VerificationDecided(approval.Id, 1, approval.BrandId), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class WithdrawApprovalEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{VerificationChanges.AdminPath}/withdraw",
                async (Guid id, WithdrawApprovalCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command with { BrandId = id }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.VerificationDecide)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("WithdrawApproval")
            .WithTags("Admin");
}
