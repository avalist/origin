using Microsoft.AspNetCore.Identity;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>
/// <see cref="IdentityUser{TKey}.AccessFailedCount"/>, <see cref="IdentityUser{TKey}.LockoutEnd"/> and
/// <see cref="LastAuthenticatorStep"/> change only through conditional updates, never through a save of this object.
/// </summary>
internal sealed class Account : IdentityUser<Guid>
{
    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>The newest authenticator time step accepted, so that a code works only once.</summary>
    public long LastAuthenticatorStep { get; set; }
}
