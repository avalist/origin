using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Origin.Modules.Identity.Domain;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>
/// The provider account with which somebody came back and that no consumer account has. It waits in a cookie, so that
/// nothing is stored before the person decides.
/// </summary>
internal sealed class PendingProviders(IDataProtectionProvider protection, IHttpContextAccessor accessor, TimeProvider time)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private readonly IDataProtector _protector = protection.CreateProtector("Origin.Identity.PendingProvider");

    /// <summary>Null if there is none, or if it is too old or not ours.</summary>
    public ProviderAccount? Find()
    {
        if (ConsumerCookie.Provider.Read(accessor.HttpContext!.Request) is not { } cookie)
            return null;

        try
        {
            var content = JsonSerializer.Deserialize<Content>(_protector.Unprotect(cookie))!;
            return time.GetUtcNow() < content.ExpiresAt
                ? new ProviderAccount(content.Provider, content.Subject, content.Email)
                : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    public void Keep(ProviderAccount account) => ConsumerCookie.Provider.Write(accessor.HttpContext!.Response,
        _protector.Protect(JsonSerializer.Serialize(
            new Content(account.Provider, account.Subject, account.Email, time.GetUtcNow() + Lifetime))));

    private sealed class Content(string provider, string subject, string? email, DateTimeOffset expiresAt)
    {
        public string Provider => provider;
        public string Subject => subject;
        public string? Email => email;
        public DateTimeOffset ExpiresAt => expiresAt;
    }
}
