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

    /// <summary>
    /// The member, if the owner can change or remove them. <paramref name="versionSeen"/> is the version the change
    /// is based on, or null if any version will do.
    /// </summary>
    public Result<Membership> ChangeableStaff(Guid membershipId, int? versionSeen = null)
    {
        var member = active.SingleOrDefault(row => row.Id == membershipId);
        if (member is null)
            return TeamError.MemberUnknown();
        if (member.Role == BrandRoles.Owner)
            return TeamError.OwnerFixed();
        if (versionSeen is not null && member.Version != versionSeen)
            return TeamError.MemberChanged();

        return member;
    }

    /// <summary>
    /// Ends the memberships that an accepted invitation replaces, and returns them. A new owner replaces the current
    /// one, and their own place as staff of this brand. New staff replace nobody.
    /// </summary>
    public IReadOnlyList<Membership> EndReplacedBy(Invitation accepted, Guid accountId, DateTimeOffset now)
    {
        if (accepted.Role != BrandRoles.Owner)
            return [];

        var replaced = active.Where(row => row.Role == BrandRoles.Owner || row.AccountId == accountId).ToList();
        foreach (var membership in replaced)
            membership.End(accepted.InvitedBy, now);

        return replaced;
    }

    private bool IsInvited(string email)
    {
        var normalized = Invitation.Normalize(email.Trim());
        return pending.Any(invitation => invitation.NormalizedEmail == normalized);
    }
}
