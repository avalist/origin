using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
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

namespace Origin.Modules.Seller.Features.ResendStaffInvitation;

internal sealed record ResendStaffInvitationCommand(Guid InvitationId) : ICommand<Result>;

/// <summary>Also restarts an expired invitation.</summary>
internal sealed class ResendStaffInvitationCommandHandler(
    SellerDbContext context, InvitationChanges changes, IActivityGate activities, IBrandContext caller,
    TimeProvider time)
    : ICommandHandler<ResendStaffInvitationCommand, Result>
{
    public async Task<Result> Handle(ResendStaffInvitationCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockTeamAsync(caller, cancellationToken))
            return TeamError.NoLongerOwner();

        var team = await context.LoadTeamAsync(caller.BrandId, cancellationToken);
        var recentEmails = await context.CountRecentStaffEmailsAsync(
            caller.BrandId, time.GetUtcNow(), cancellationToken);
        var resendable = team.StaffInvitationToResend(request.InvitationId, recentEmails);
        if (!resendable.TryGetValue(out var invitation))
            return resendable.Errors[0];

        changes.Issue(invitation);
        changes.AuditByBrandUser(AuditActions.InvitationResent, invitation);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class ResendStaffInvitationEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{TeamChanges.Path}/invitations/{{id:guid}}/resend",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new ResendStaffInvitationCommand(id), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound,
                StatusCodes.Status429TooManyRequests)
            .WithName("ResendStaffInvitation")
            .WithTags("Brand");
}
