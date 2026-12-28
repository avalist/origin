using System.Security.Claims;
using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.AcceptInvitation;

internal sealed record AcceptInvitationCommand(string Token) : ICommand<Result>
{
    /// <summary>Set by the endpoint, never read from the request body.</summary>
    [JsonIgnore]
    public Guid AccountId { get; init; }

    // The generated text of a record would put the token into logs.
    public override string ToString() => nameof(AcceptInvitationCommand);
}

internal sealed class AcceptInvitationValidator : AbstractValidator<AcceptInvitationCommand>
{
    public AcceptInvitationValidator() => RuleFor(command => command.Token).InvitationToken();
}

/// <summary>Turns a waiting invitation into a membership, in one transaction.</summary>
internal sealed class AcceptInvitationCommandHandler(
    SellerDbContext context, InvitationChanges changes, IActivityGate activities, IBrandAccounts accounts,
    TimeProvider time)
    : ICommandHandler<AcceptInvitationCommand, Result>
{
    public async Task<Result> Handle(AcceptInvitationCommand request, CancellationToken cancellationToken)
    {
        var hash = InvitationTokens.Hash(request.Token);
        var brandId = await context.Invitations.Where(row => row.TokenHash == hash)
            .Select(row => (Guid?)row.BrandId).SingleOrDefaultAsync(cancellationToken);
        if (brandId is null)
            return InvitationError.Invalid();
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, brandId.Value, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockBrandAsync(brandId.Value, cancellationToken);

        // Read after the lock, so that a second use, a resend or a withdrawal at the same moment is seen.
        var now = time.GetUtcNow();
        var invitation = await context.Invitations.SingleOrDefaultAsync(
            row => row.TokenHash == hash && row.Status == InvitationStatus.Pending, cancellationToken);
        if (invitation is null || invitation.IsExpired(now))
            return InvitationError.Invalid();

        var emails = await accounts.FindEmailsAsync([request.AccountId], cancellationToken);
        // The same as Identity's normalization of account addresses.
        if (emails.GetValueOrDefault(request.AccountId)?.Normalize().ToUpperInvariant() != invitation.NormalizedEmail)
            return InvitationError.NotForAccount();
        if ((await accounts.FindAsync(invitation.Email, cancellationToken)).State == BrandAccountState.Unavailable)
            return InvitationError.AccountUnavailable();

        await EndReplacedAsync(invitation, request.AccountId, now, cancellationToken);
        if (await context.Memberships.AnyAsync(
                row => row.AccountId == request.AccountId && row.EndedAt == null, cancellationToken))
            return InvitationError.AccountUnavailable();

        var membership = new Membership
        {
            Id = Guid.CreateVersion7(now),
            BrandId = invitation.BrandId,
            AccountId = request.AccountId,
            Role = invitation.Role,
            StartedAt = now
        };
        context.Add(membership);
        context.AddRange(invitation.Rights.Select(right => new MembershipRight
        {
            BrandId = invitation.BrandId,
            MembershipId = membership.Id,
            Right = right
        }));
        invitation.Accept(now);
        changes.AuditByBrandUser(AuditActions.InvitationAccepted, invitation);
        changes.AuditByBrandUser(AuditActions.MembershipStarted, membership, invitation);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_memberships_active_account"
        })
        {
            // The account joined another brand at the same moment.
            return InvitationError.AccountUnavailable();
        }

        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }

    /// <summary>
    /// A new owner replaces the current one, and their own place as staff of this brand. Saved before the new
    /// membership is added, because the database allows one active owner and one active membership at any moment.
    /// </summary>
    private async Task EndReplacedAsync(
        Invitation invitation, Guid accountId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (invitation.Role != BrandRoles.Owner)
            return;

        var replaced = await context.Memberships
            .Where(row => row.BrandId == invitation.BrandId && row.EndedAt == null
                && (row.Role == BrandRoles.Owner || row.AccountId == accountId))
            .ToListAsync(cancellationToken);
        foreach (var membership in replaced)
        {
            membership.End(invitation.InvitedBy, now);
            changes.AuditByBrandUser(AuditActions.MembershipEnded, membership, invitation);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>Needs only an active brand session, because the caller has no membership yet.</summary>
internal sealed class AcceptInvitationEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/brand/invitations/accept",
                async (AcceptInvitationCommand command, ClaimsPrincipal user, ISender sender,
                        CancellationToken cancellationToken) =>
                    (await sender.Send(
                        command with { AccountId = Guid.Parse(user.FindFirstValue(BrandClaims.Account)!) },
                        cancellationToken))
                    .ToHttpResult(() => TypedResults.NoContent()))
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status409Conflict)
            .WithName("AcceptInvitation")
            .WithTags("Brand");
}
