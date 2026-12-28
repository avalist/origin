using Microsoft.AspNetCore.Http;
using Origin.Modules.Identity.Domain;

namespace Origin.Modules.Identity.Infrastructure;

internal static class SessionCookie
{
    /// <summary>The prefix makes a browser refuse the cookie unless it is Secure, for this host and all paths.</summary>
    public static string Name(SessionAudience audience) =>
        audience == SessionAudience.Brand ? "__Host-origin-brand" : "__Host-origin-admin";

    public static void Write(HttpResponse response, SessionAudience audience, string token) =>
        response.Cookies.Append(Name(audience), token, Options());

    public static void Delete(HttpResponse response, SessionAudience audience) =>
        response.Cookies.Delete(Name(audience), Options());

    private static CookieOptions Options() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/"
    };
}
