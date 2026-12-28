using FluentValidation;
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

namespace Origin.Modules.Seller.Features.InviteStaff;

/// <summary>The brand is the caller's own. <c>Rights</c> can be empty.</summary>
internal sealed record InviteStaffCommand(string Email, IReadOnlyList<string> Rights) : ICommand<Result<IssuedInvitation>>
{
    // The generated text of a record would put the address into logs.
    public override string ToString() => nameof(InviteStaffCommand);
}

internal sealed class InviteStaffValidator : AbstractValidator<InviteStaffCommand>
{
    public InviteStaffValidator()
    {
        RuleFor(command => command.Email).InvitedAddress();
        RuleFor(command => command.Rights).StaffRights();
    }
}

/// <summary>The answer is the same whether or not the address has an account or a place in another brand.</summary>
internal sealed class InviteStaffCommandHandler(
    SellerDbContext context, InvitationChanges changes, IActivityGate activities, IBrandContext caller,
    IActorContext actor, TimeProvider time)
    : ICommandHandler<InviteStaffCommand, Result<IssuedInvitation>>
{
    public async Task<Result<IssuedInvitation>> Handle(InviteStaffCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockTeamAsync(caller, cancellationToken))
            return TeamError.NoLongerOwner();

        var email = request.Email.Trim();
        var normalized = Invitation.Normalize(email);
        if (await context.Invitations.AnyAsync(
                row => row.BrandId == caller.BrandId && row.Status == InvitationStatus.Pending
                    && row.NormalizedEmail == normalized,
                cancellationToken))
            return InvitationError.Pending();

        var staff = await context.Memberships.CountAsync(
            row => row.BrandId == caller.BrandId && row.Role == BrandRoles.Staff && row.EndedAt == null,
            cancellationToken);
        var waiting = await context.Invitations.CountAsync(
            row => row.BrandId == caller.BrandId && row.Role == BrandRoles.Staff
                && row.Status == InvitationStatus.Pending,
            cancellationToken);
        if (staff + waiting >= TeamLimits.Staff)
            return TeamError.Full();

        var now = time.GetUtcNow();
        if (await context.IsSendLimitReachedAsync(caller.BrandId, now, cancellationToken))
            return TeamError.SendLimit();

        var invitation = new Invitation
        {
            Id = Guid.CreateVersion7(now),
            BrandId = caller.BrandId,
            Role = BrandRoles.Staff,
            Email = email,
            NormalizedEmail = normalized,
            Rights = request.Rights.Ordered(),
            TokenHash = [],
            Status = InvitationStatus.Pending,
            InvitedBy = actor.AccountId!.Value,
            CreatedAt = now
        };
        changes.Issue(invitation);
        context.Add(invitation);
        changes.AuditByBrandUser(AuditActions.InvitationIssued, invitation);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new IssuedInvitation(invitation.Id, invitation.ExpiresAt);
    }
}

internal sealed class InviteStaffEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{TeamChanges.Path}/invitations",
                async (InviteStaffCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken))
                        .ToHttpResult(issued => TypedResults.Created((string?)null, issued)))
            .RequireBrandOwner()
            .Produces<IssuedInvitation>(StatusCodes.Status201Created)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status409Conflict, StatusCodes.Status429TooManyRequests)
            .WithName("InviteStaff")
            .WithTags("Brand");
}
