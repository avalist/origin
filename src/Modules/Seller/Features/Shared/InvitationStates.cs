using Origin.Modules.Seller.Domain;

namespace Origin.Modules.Seller.Features.Shared;

internal static class InvitationStates
{
    /// <summary>
    /// <c>Status</c> is <c>pending</c>, <c>expired</c>, <c>accepted</c> or <c>revoked</c>. The email status is set
    /// only while the invitation can still be sent again.
    /// </summary>
    public static (string Status, string? EmailStatus) Describe(
        this Invitation invitation, DateTimeOffset now,
        IReadOnlyDictionary<(Guid InvitationId, int IssueNumber), string> sent)
    {
        if (invitation.Status != InvitationStatus.Pending)
            return (invitation.Status, null);

        return (invitation.IsExpired(now) ? "expired" : invitation.Status,
            sent.GetValueOrDefault((invitation.Id, invitation.IssueNumber), "waiting"));
    }
}
