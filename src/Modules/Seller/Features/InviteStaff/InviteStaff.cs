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

        var now = time.GetUtcNow();
        var team = await context.LoadTeamAsync(caller.BrandId, cancellationToken);
        var recentEmails = await context.CountRecentStaffEmailsAsync(caller.BrandId, now, cancellationToken);
        var invited = team.InviteStaff(
            request.Email, request.Rights.Ordered(), recentEmails, actor.AccountId!.Value, now);
        if (!invited.TryGetValue(out var invitation))
            return invited.Errors[0];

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
