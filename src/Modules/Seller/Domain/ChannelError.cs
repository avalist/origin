using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class ChannelError
{
    /// <summary>The same for a channel that was removed or belongs to another brand.</summary>
    public static Error Unknown() => Error.NotFound("channel_unknown", "The channel does not exist or was removed");

    public static Error AddressInvalid() => Error.Validation(
        "address_invalid",
        $"Give a public https address of this type, without a user name or port, of at most {Channel.AddressLength} characters.",
        "address");

    public static Error Limit() =>
        Error.Conflict("channel_limit", $"A brand can have at most {Channel.Limit} channels");

    /// <summary>Also if the channel is not in review when an operator decides.</summary>
    public static Error Changed() =>
        Error.Conflict("channel_changed", "The channel was changed in the meantime. Load it again.");

    public static Error NotLive() =>
        Error.Conflict("channel_not_live", "Only a live channel can be put into review");
}
