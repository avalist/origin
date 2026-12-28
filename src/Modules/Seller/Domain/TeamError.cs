using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class TeamError
{
    public static Error Full() =>
        Error.Conflict("team_limit", $"A brand can have at most {TeamLimits.Staff} staff, counting waiting invitations");

    public static Error SendLimit() => Error.RateLimited(
        "invitation_limit", $"A brand can send at most {TeamLimits.DailyEmails} staff invitation emails in 24 hours");

    public static Error MemberUnknown() => Error.NotFound("member_unknown", "The member does not exist or was removed");

    public static Error MemberChanged() =>
        Error.Conflict("member_changed", "The member was changed in the meantime. Load it again.");

    /// <summary>The owner is changed by an operator only.</summary>
    public static Error OwnerFixed() => Error.Forbidden("permission_denied", "The owner cannot be changed here");

    /// <summary>The caller stopped being the owner while the request was waiting.</summary>
    public static Error NoLongerOwner() => Error.Forbidden("permission_denied", "You no longer own this brand");
}

internal static class TeamLimits
{
    public const int Staff = 20;
    public const int DailyEmails = 10;
}
