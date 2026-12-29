using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class ChannelError
{
    /// <summary>The same for a channel or check that was removed or belongs to another brand.</summary>
    public static Error Unknown() => Error.NotFound("channel_unknown", "The channel does not exist or was removed");

    public static Error AddressInvalid() => Error.Validation(
        "address_invalid",
        $"Give a public https address of this type, without a user name or port, of at most {Channel.AddressLength} characters.",
        "address");

    public static Error Limit() =>
        Error.Conflict("channel_limit", $"A brand can have at most {Channel.Limit} channels");

    /// <summary>Also for a channel that has no check to submit, or no verification to withdraw.</summary>
    public static Error CheckChanged() =>
        Error.Conflict("check_changed", "The check was changed in the meantime. Load it again.");

    public static Error CodeWrong() => Error.Rejected("channel_code_wrong", "This is not the code of the check");

    public static Error InUse() =>
        Error.Conflict("channel_in_use", "The address is verified for another brand");
}
