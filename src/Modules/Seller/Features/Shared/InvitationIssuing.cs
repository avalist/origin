using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Invitations;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.Shared;

/// <summary>What every change to an invitation writes. Nothing is saved here.</summary>
internal sealed class InvitationChanges(
    SellerDbContext context, InvitationTokens tokens, IActorContext actor, RecoverySettings recovery,
    TimeProvider time)
{
    /// <summary>Gives the invitation a new link and asks the worker to send it.</summary>
    public void Issue(Invitation invitation)
    {
        var now = time.GetUtcNow();
        var (hash, encrypted) = tokens.Create();
        invitation.Issue(hash, encrypted, now);
        context.Add(new InvitationSend
        {
            Id = Guid.CreateVersion7(now),
            BrandId = invitation.BrandId,
            InvitationId = invitation.Id,
            IssueNumber = invitation.IssueNumber,
            SentAt = now
        });
        context.AppendEvent(new InvitationIssued(invitation.Id, invitation.IssueNumber), recovery, time);
    }

    /// <summary>The record names the brand as its scope and holds no address.</summary>
    public void Audit(string action, Invitation invitation) =>
        Audit("operator", action, new AuditTarget("invitation", invitation.Id.ToString()), invitation);

    /// <summary>The same for what the invited brand user does with it.</summary>
    public void AuditByBrandUser(string action, Invitation invitation) =>
        AuditByBrandUser(action, new AuditTarget("invitation", invitation.Id.ToString()), invitation);

    public void AuditByBrandUser(string action, Membership membership, Invitation invitation) =>
        AuditByBrandUser(action, new AuditTarget("membership", membership.Id.ToString()), invitation);

    private void AuditByBrandUser(string action, AuditTarget target, Invitation invitation) =>
        Audit("brand_user", action, target, invitation);

    private void Audit(string actorType, string action, AuditTarget target, Invitation invitation) =>
        context.AppendAudit(
            new AuditEntry(action, new AuditActor(actorType, actor.AccountId!.Value.ToString()), target,
                AuditOutcome.Success)
            {
                Scope = new AuditTarget("brand", invitation.BrandId.ToString()),
                // Older invitations can still be resent, revoked or accepted.
                Reason = invitation.Reason?.Contains('@') == true ? "[redacted]" : invitation.Reason
            },
            time);
}
