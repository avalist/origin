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
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.ResendOwnerInvitation;

internal sealed record ResendOwnerInvitationCommand(Guid BrandId, Guid InvitationId) : ICommand<Result>;

/// <summary>Also restarts an expired invitation.</summary>
internal sealed class ResendOwnerInvitationCommandHandler(
    SellerDbContext context, InvitationChanges changes, IActivityGate activities)
    : ICommandHandler<ResendOwnerInvitationCommand, Result>
{
    public async Task<Result> Handle(ResendOwnerInvitationCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, request.BrandId, cancellationToken);
        if (allowed.IsFailure)
        {
            return await context.Brands.AnyAsync(row => row.Id == request.BrandId, cancellationToken)
                ? allowed.Errors[0]
                : BrandError.Unknown();
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockBrandAsync(request.BrandId, cancellationToken))
            return BrandError.Unknown();

        var invitation = await context.Invitations.SingleOrDefaultAsync(
            row => row.Id == request.InvitationId && row.BrandId == request.BrandId && row.Role == BrandRoles.Owner
                && row.Status == InvitationStatus.Pending,
            cancellationToken);
        if (invitation is null)
            return InvitationError.Unknown();

        changes.Issue(invitation);
        changes.Audit(AuditActions.InvitationResent, invitation);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class ResendOwnerInvitationEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{BrandResponses.Path}/{{id:guid}}/owner-invitations/{{invitationId:guid}}/resend",
                async (Guid id, Guid invitationId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new ResendOwnerInvitationCommand(id, invitationId), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.BrandManage)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("ResendOwnerInvitation")
            .WithTags("Admin");
}
