using Microsoft.AspNetCore.Identity;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>The hash of a password that nobody has. Made once, because hashing is slow on purpose.</summary>
internal sealed class DecoyHash
{
    private string? _value;

    public string Get(IPasswordHasher<Account> hasher) =>
        _value ??= hasher.HashPassword(new Account(), Guid.NewGuid().ToString());
}

/// <summary>
/// Runs a password check when there is no password to check, so that a refusal takes about as long as a wrong
/// password.
/// </summary>
internal sealed class PasswordDecoy(IPasswordHasher<Account> hasher, DecoyHash hash)
{
    public void Check(string password) => hasher.VerifyHashedPassword(new Account(), hash.Get(hasher), password);
}
