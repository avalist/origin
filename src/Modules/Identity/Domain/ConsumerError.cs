using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Identity.Domain;

internal static class ConsumerError
{
    /// <summary>The same for everyone, so that it does not tell whether the address has an account.</summary>
    public static Error CodeLimit() => Error.RateLimited("code_limit", "Too many codes were sent to this address");
}
