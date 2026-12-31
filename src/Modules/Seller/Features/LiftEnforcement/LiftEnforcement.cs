using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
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

namespace Origin.Modules.Seller.Features.LiftEnforcement;

/// <summary>The owner sees <c>Reason</c>.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record LiftRequest(string Reason);

/// <summary>Ends one restriction or termination. Others on the same target stay.</summary>
internal sealed record LiftEnforcementCommand(Guid BrandId, Guid ActionId, string Reason) : ICommand<Result>;

internal sealed class LiftEnforcementValidator : AbstractValidator<LiftEnforcementCommand>
{
    public LiftEnforcementValidator() => RuleFor(command => command.Reason).OwnerReason();
}

internal sealed class LiftEnforcementCommandHandler(
    SellerDbContext context, IActorContext actor, RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<LiftEnforcementCommand, Result>
{
    public async Task<Result> Handle(LiftEnforcementCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockBrandAsync(request.BrandId, cancellationToken))
            return BrandError.Unknown();

        var action = await context.EnforcementActions.SingleOrDefaultAsync(
            row => row.BrandId == request.BrandId && row.Id == request.ActionId, cancellationToken);
        if (action is null)
            return EnforcementError.Unknown();
        var lifted = action.Lift(request.Reason, actor.AccountId!.Value, time.GetUtcNow());
        if (lifted.IsFailure)
            return lifted;

        context.AuditByOperator(AuditActions.EnforcementLifted, action.ToAuditTarget(), action.BrandId, actor, time);
        context.AppendEvent(action.ToChanged(), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class LiftEnforcementEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{EnforcementChanges.AdminPath}/{{actionId:guid}}/lift",
                async (Guid id, Guid actionId, LiftRequest body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new LiftEnforcementCommand(id, actionId, body.Reason), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.EnforcementManage)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("LiftEnforcement")
            .WithTags("Admin");
}
