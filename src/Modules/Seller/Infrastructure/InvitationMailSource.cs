using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Invitations;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Infrastructure;

internal sealed class InvitationMailSource(
    SellerDbContext context, IActivityGate activities, InvitationTokens tokens, BrandPortal portal, TimeProvider time)
    : IInvitationMail
{
    public async Task<InvitationMailLookup> FindAsync(
        Guid invitationId, int issueNumber, CancellationToken cancellationToken)
    {
        var invitation = await context.Invitations.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == invitationId, cancellationToken);
        if (invitation is not { Status: InvitationStatus.Pending, EncryptedToken: { } encrypted }
            || invitation.IssueNumber != issueNumber)
            return new InvitationMailLookup(InvitationMailState.Ended);
        if (invitation.IsExpired(time.GetUtcNow()))
            return new InvitationMailLookup(InvitationMailState.Expired);

        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, invitation.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return new InvitationMailLookup(InvitationMailState.ActivityDenied);
        if (portal.InvitationLink(tokens.Decrypt(encrypted)) is not { } link)
            return new InvitationMailLookup(InvitationMailState.OriginMissing);

        var brand = await context.Brands.AsNoTracking()
            .SingleAsync(row => row.Id == invitation.BrandId, cancellationToken);
        return new InvitationMailLookup(InvitationMailState.Ready, new InvitationMail
        {
            Address = invitation.Email,
            BrandName = brand.Name,
            Role = invitation.Role,
            Link = link,
            ExpiresAt = invitation.ExpiresAt
        });
    }
}
