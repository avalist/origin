using Microsoft.AspNetCore.Http;
using Origin.Modules.Identity.Domain;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>
/// The cookies of the consumer area. They are Lax, because a browser leaves a Strict cookie out when a sign-in
/// provider sends the person back.
/// </summary>
internal sealed class ConsumerCookie
{
    /// <summary>The prefix makes a browser refuse the cookie unless it is Secure, for this host and all paths.</summary>
    public static ConsumerCookie Session { get; } = new("__Host-origin-consumer", ConsumerSession.Lifetime);

    /// <summary>Ties a code to the browser that asked for it.</summary>
    public static ConsumerCookie Code { get; } = new("__Host-origin-code", ConsumerCode.Lifetime);

    private readonly string _name;
    private readonly TimeSpan _lifetime;

    private ConsumerCookie(string name, TimeSpan lifetime)
    {
        _name = name;
        _lifetime = lifetime;
    }

    /// <summary>The hash of the token in the cookie, which is how the database knows it. Null without a cookie.</summary>
    public byte[]? ReadHash(HttpRequest request) =>
        request.Cookies.TryGetValue(_name, out var token) && !string.IsNullOrEmpty(token) ? SecretCode.Hash(token) : null;

    public void Write(HttpResponse response, string token)
    {
        var options = Options();
        options.MaxAge = _lifetime;
        response.Cookies.Append(_name, token, options);
    }

    public void Delete(HttpResponse response) => response.Cookies.Delete(_name, Options());

    private static CookieOptions Options() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        Path = "/"
    };
}
