using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class InvitationError
{
    public static Error Unknown() => Error.NotFound("invitation_unknown", "The invitation does not exist or has ended");

    public static Error Pending() => Error.Conflict("invitation_pending", "An invitation is already waiting");

    public static Error ReasonRequired() =>
        Error.Validation("reason_required", "Give a reason for changing the owner.", "reason");
}
