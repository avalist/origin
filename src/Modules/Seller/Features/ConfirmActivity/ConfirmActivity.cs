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
using Origin.Modules.Seller.Features.CheckInactivity;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.ConfirmActivity;

internal sealed record ConfirmActivityCommand : ICommand<Result>;

/// <summary>
/// Ends the inactivity of the caller's brand, and does nothing for an active one. It asks for neither onboarding nor an
/// approval, because it only removes one of several conditions.
/// </summary>
internal sealed class ConfirmActivityCommandHandler(
    SellerDbContext context, IBrandContext caller, IActorContext actor, BrandInactivity inactivity,
    RecoverySettings recovery, TimeProvider time) : ICommandHandler<ConfirmActivityCommand, Result>
{
    public async Task<Result> Handle(ConfirmActivityCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockBrandAsync(caller.BrandId, cancellationToken);
        var brand = await context.Brands.SingleAsync(row => row.Id == caller.BrandId, cancellationToken);
        var now = time.GetUtcNow();
        if (!inactivity.IsInactive(brand.LastActiveOn, now))
            return Result.Success();

        var today = BrandInactivity.DayOf(now);
        brand.ConfirmActive(today);
        context.AppendEvent(
            new BrandInactivityCheck(brand.Id, today, InactivityStep.Warn), recovery, time, inactivity.WarnsAt(today));
        var target = new AuditTarget("brand", brand.Id.ToString());
        context.AppendAudit(
            new AuditEntry(AuditActions.BrandActivityConfirmed,
                new AuditActor("brand_user", actor.AccountId!.Value.ToString()), target, AuditOutcome.Success)
            { Scope = target },
            time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class ConfirmActivityEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/brand/activity/confirm",
                async (ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new ConfirmActivityCommand(), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandRight(BrandRights.ProductsManage)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("ConfirmBrandActivity")
            .WithTags("Brand");
}
