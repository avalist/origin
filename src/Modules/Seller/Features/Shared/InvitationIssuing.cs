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
        context.AppendAudit(
            new AuditEntry(action, new AuditActor("operator", actor.AccountId!.Value.ToString()),
                new AuditTarget("invitation", invitation.Id.ToString()), AuditOutcome.Success)
            {
                Scope = new AuditTarget("brand", invitation.BrandId.ToString()),
                Reason = invitation.Reason
            },
            time);
}
