using Microsoft.AspNetCore.Http;

namespace Origin.Modules.Reporting.Infrastructure;

/// <summary>
/// Tells a person's visit from a known bot or a prefetch. A bot that poses as a browser passes. The headers are
/// never stored or logged.
/// </summary>
internal static class VisitorHeaders
{
    // "facebookexternalhit" is also in the user agent of LINE's link preview, but not of its in-app browser.
    private static readonly string[] Bots =
    [
        "bot", "crawl", "spider", "slurp", "facebookexternalhit", "whatsapp/", "preview", "headless", "lighthouse",
        "curl/", "wget/", "python", "java/", "go-http-client", "axios", "undici"
    ];

    private static readonly string[] PrefetchHeaders = ["Sec-Purpose", "Purpose", "X-Purpose", "X-Moz"];
    private static readonly string[] Prefetches = ["prefetch", "prerender", "preview"];

    public static bool ShowAPerson(IHeaderDictionary headers)
    {
        var userAgent = headers.UserAgent.ToString().Trim();
        // Next.js sends exactly "node" if the storefront forgets to forward the visitor's own user agent.
        return userAgent.Length > 0
            && !userAgent.Equals("node", StringComparison.OrdinalIgnoreCase)
            && !ContainsAny(userAgent, Bots)
            && !PrefetchHeaders.Any(name => ContainsAny(headers[name].ToString(), Prefetches));
    }

    private static bool ContainsAny(string value, string[] words) =>
        words.Any(word => value.Contains(word, StringComparison.OrdinalIgnoreCase));
}
