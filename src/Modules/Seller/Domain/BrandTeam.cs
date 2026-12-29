using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

/// <summary>
/// The people of a brand and the invitations still waiting, with the rules for changing them. Load it while holding
/// the brand's lock, so that nobody else changes the team in between.
/// </summary>
internal sealed class BrandTeam(
    Guid brandId, IReadOnlyCollection<Membership> active, IReadOnlyCollection<Invitation> pending)
{
    /// <summary><paramref name="recentEmails"/> is the number of staff invitation emails of the last 24 hours.</summary>
    public Result<Invitation> InviteStaff(
        string email, string[] rights, int recentEmails, Guid invitedBy, DateTimeOffset now)
    {
        if (IsInvited(email))
            return InvitationError.Pending();
        if (active.Count(member => member.Role == BrandRoles.Staff)
            + pending.Count(invitation => invitation.Role == BrandRoles.Staff) >= TeamLimits.Staff)
            return TeamError.Full();
        if (recentEmails >= TeamLimits.DailyEmails)
            return TeamError.SendLimit();

        return Invitation.ForStaff(brandId, email, rights, invitedBy, now);
    }

    /// <summary>A brand waits for one new owner at a time. Replacing an owner needs a reason.</summary>
    public Result<Invitation> InviteOwner(string email, string? reason, Guid invitedBy, DateTimeOffset now)
    {
        if (IsInvited(email) || pending.Any(invitation => invitation.Role == BrandRoles.Owner))
            return InvitationError.Pending();

        var hasOwner = active.Any(member => member.Role == BrandRoles.Owner);
        if (hasOwner && reason is null)
            return InvitationError.ReasonRequired();

        return Invitation.ForOwner(brandId, email, hasOwner ? reason : null, invitedBy, now);
    }

    /// <summary>The waiting staff invitation, expired or not, if another email can be sent for it.</summary>
    public Result<Invitation> StaffInvitationToResend(Guid invitationId, int recentEmails)
    {
        var invitation = pending.SingleOrDefault(row => row.Id == invitationId && row.Role == BrandRoles.Staff);
        if (invitation is null)
            return InvitationError.Unknown();
        if (recentEmails >= TeamLimits.DailyEmails)
            return TeamError.SendLimit();

        return invitation;
    }

    private bool IsInvited(string email)
    {
        var normalized = Invitation.Normalize(email.Trim());
        return pending.Any(invitation => invitation.NormalizedEmail == normalized);
    }
}
