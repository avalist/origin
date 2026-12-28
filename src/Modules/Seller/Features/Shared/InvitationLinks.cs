using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.Shared;

/// <summary>What opening a link and starting setup from it check. Accepting checks again under the brand lock.</summary>
internal sealed class InvitationLinks(
    SellerDbContext context, IActivityGate activities, IBrandAccounts accounts, TimeProvider time)
{
    /// <summary>
    /// The waiting invitation of this link and what its address can do. It fails if the link does not work, onboarding
    /// is not allowed or the account of the address cannot join.
    /// </summary>
    public async Task<Result<(Invitation Invitation, BrandAccountState Account)>> FindAsync(
        string token, CancellationToken cancellationToken)
    {
        var hash = InvitationTokens.Hash(token);
        var invitation = await context.Invitations.AsNoTracking()
            .SingleOrDefaultAsync(row => row.TokenHash == hash, cancellationToken);
        if (invitation is not { Status: InvitationStatus.Pending } || invitation.IsExpired(time.GetUtcNow()))
            return InvitationError.Invalid();

        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, invitation.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];

        var account = await accounts.FindAsync(invitation.Email, cancellationToken);
        if (account.State == BrandAccountState.Unavailable
            || (account.Id is { } id && await context.Memberships.AnyAsync(
                row => row.AccountId == id && row.EndedAt == null && row.BrandId != invitation.BrandId,
                cancellationToken)))
            return InvitationError.AccountUnavailable();

        return (invitation, account.State);
    }
}
