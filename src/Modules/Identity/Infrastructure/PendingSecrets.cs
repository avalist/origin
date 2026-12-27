using Microsoft.AspNetCore.DataProtection;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>Encrypts a new authenticator secret while it waits on the session for its first correct code.</summary>
internal sealed class PendingSecrets(IDataProtectionProvider protection)
{
    private readonly IDataProtector _protector = protection.CreateProtector("Origin.Identity.PendingAuthenticatorKey");

    public string Protect(string secret) => _protector.Protect(secret);

    public string Unprotect(string stored) => _protector.Unprotect(stored);
}
