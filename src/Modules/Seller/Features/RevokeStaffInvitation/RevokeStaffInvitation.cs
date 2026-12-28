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

namespace Origin.Modules.Seller.Features.RevokeStaffInvitation;

internal sealed record RevokeStaffInvitationCommand(Guid InvitationId) : ICommand<Result>;

/// <summary>Works while onboarding is paused, so that a link can always be stopped.</summary>
internal sealed class RevokeStaffInvitationCommandHandler(
    SellerDbContext context, InvitationChanges changes, IBrandContext caller, TimeProvider time)
    : ICommandHandler<RevokeStaffInvitationCommand, Result>
{
    public async Task<Result> Handle(RevokeStaffInvitationCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockTeamAsync(caller, cancellationToken))
            return TeamError.NoLongerOwner();

        var invitation = await context.FindStaffInvitationAsync(caller.BrandId, request.InvitationId, cancellationToken);
        if (invitation is null)
            return InvitationError.Unknown();

        invitation.Revoke(time.GetUtcNow());
        changes.AuditByBrandUser(AuditActions.InvitationRevoked, invitation);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class RevokeStaffInvitationEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{TeamChanges.Path}/invitations/{{id:guid}}/revoke",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new RevokeStaffInvitationCommand(id), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("RevokeStaffInvitation")
            .WithTags("Brand");
}
