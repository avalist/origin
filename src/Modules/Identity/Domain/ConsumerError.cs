using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Identity.Domain;

internal static class ConsumerError
{
    /// <summary>The same for everyone, so that it does not tell whether the address has an account.</summary>
    public static Error CodeLimit() => Error.RateLimited("code_limit", "Too many codes were sent to this address");

    public static Error EmailCodesOff() => Error.Forbidden("email_codes_off", "Codes by email are not available");

    public static Error NotFresh() => Error.Forbidden("sign_in_not_fresh", "Sign in again to change this");

    public static Error EmailTaken() => Error.Conflict("email_taken", "This email already has an account");

    public static Error ProviderAttemptEnded() => Error.Conflict("provider_attempt_ended", "Start again with the provider");

    public static Error ProviderTaken() => Error.Conflict("provider_taken", "This belongs to another account");

    public static Error ProviderAlreadyConnected() =>
        Error.Conflict("provider_already_connected", "Another account of this provider is already connected");

    public static Error LastWayIn() => Error.Conflict("last_way_in", "Add another way to sign in first");

    public static Error ProviderUnknown() => Error.NotFound("provider_unknown", "This provider is not offered");
}
