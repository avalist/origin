using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class InvitationError
{
    public static Error Unknown() => Error.NotFound("invitation_unknown", "The invitation does not exist or has ended");

    public static Error Pending() => Error.Conflict("invitation_pending", "An invitation is already waiting");

    /// <summary>One answer for every link that no longer works, so that it tells nothing about why.</summary>
    public static Error Invalid() => Error.Rejected("invitation_invalid", "This invitation link does not work");

    public static Error NotForAccount() =>
        Error.Forbidden("invitation_not_for_account", "This invitation is for another email address");

    public static Error AccountUnavailable() =>
        Error.Conflict("account_unavailable", "This account cannot join. Contact the person who invited you.");

    public static Error ReasonRequired() =>
        Error.Validation("reason_required", "Give a reason for changing the owner.", "reason");
}
