using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.RevokeOwnerInvitation;

internal sealed record RevokeOwnerInvitationCommand(Guid BrandId, Guid InvitationId) : ICommand<Result>;

/// <summary>Works while onboarding is paused, so that a link can always be stopped.</summary>
internal sealed class RevokeOwnerInvitationCommandHandler(
    SellerDbContext context, InvitationChanges changes, TimeProvider time)
    : ICommandHandler<RevokeOwnerInvitationCommand, Result>
{
    public async Task<Result> Handle(RevokeOwnerInvitationCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockBrandAsync(request.BrandId, cancellationToken))
            return BrandError.Unknown();

        var invitation = await context.Invitations.SingleOrDefaultAsync(
            row => row.Id == request.InvitationId && row.BrandId == request.BrandId && row.Role == BrandRoles.Owner
                && row.Status == InvitationStatus.Pending,
            cancellationToken);
        if (invitation is null)
            return InvitationError.Unknown();

        invitation.Revoke(time.GetUtcNow());
        changes.Audit(AuditActions.InvitationRevoked, invitation);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class RevokeOwnerInvitationEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{BrandResponses.Path}/{{id:guid}}/owner-invitations/{{invitationId:guid}}/revoke",
                async (Guid id, Guid invitationId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new RevokeOwnerInvitationCommand(id, invitationId), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.BrandManage)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("RevokeOwnerInvitation")
            .WithTags("Admin");
}
