using Microsoft.AspNetCore.Http;

namespace Origin.Modules.Identity.Infrastructure;

internal static class SessionCookie
{
    /// <summary>The prefix makes a browser refuse the cookie unless it is Secure, for this host and all paths.</summary>
    public const string Name = "__Host-origin-admin";

    public static void Write(HttpResponse response, string token) => response.Cookies.Append(Name, token, Options());

    public static void Delete(HttpResponse response) => response.Cookies.Delete(Name, Options());

    private static CookieOptions Options() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/"
    };
}
