using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.RemoveStaff;

internal sealed record RemoveStaffCommand(Guid MembershipId) : ICommand<Result>;

/// <summary>Works while onboarding is paused, so that access can always be ended.</summary>
internal sealed class RemoveStaffCommandHandler(
    SellerDbContext context, IBrandContext caller, IActorContext actor, TimeProvider time)
    : ICommandHandler<RemoveStaffCommand, Result>
{
    public async Task<Result> Handle(RemoveStaffCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockTeamAsync(caller, cancellationToken))
            return TeamError.NoLongerOwner();

        var member = await context.FindMemberAsync(caller.BrandId, request.MembershipId, cancellationToken);
        if (member is null)
            return TeamError.MemberUnknown();
        if (member.Role == BrandRoles.Owner)
            return TeamError.OwnerFixed();

        member.End(actor.AccountId!.Value, time.GetUtcNow());
        context.AuditMember(AuditActions.MembershipEnded, member, actor.AccountId.Value, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class RemoveStaffEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{TeamChanges.Path}/members/{{id:guid}}/revoke",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new RemoveStaffCommand(id), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("RemoveStaff")
            .WithTags("Brand");
}
