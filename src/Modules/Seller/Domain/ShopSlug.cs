using System.Text.RegularExpressions;
using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

/// <summary>The rules for the address of a shop, which is the first part of the path in the storefront.</summary>
internal static partial class ShopSlug
{
    public const int ShortestLength = 3;
    public const int LongestLength = 40;

    /// <summary>Paths that the storefront uses or may need, and words that would pass for the platform itself.</summary>
    private static readonly HashSet<string> Reserved = new(StringComparer.Ordinal)
    {
        "about", "account", "admin", "api", "articles", "assets", "auth", "brand", "brands", "cart", "carts",
        "categories", "category", "chocolate", "coffee", "coffees", "coffee-collective", "collections", "contact",
        "craft-chocolate", "discover", "events", "favorites", "feed", "following", "help", "home", "journal", "legal",
        "login", "logout", "matcha", "new", "new-releases", "news", "origin", "press", "privacy", "products", "register",
        "roasters", "robots", "search", "shop", "shops", "sign-in", "sign-up", "sitemap", "static", "storefront",
        "support", "system", "tastes", "tea", "terms", "www"
    };

    /// <summary>The form that is stored, shown and compared.</summary>
    public static Result<string> Normalize(string? slug)
    {
        var text = slug?.Trim() ?? "";
        // Checked before the letters are made small, because some letters of other scripts become a-z.
        if (text.Length is < ShortestLength or > LongestLength || !Format().IsMatch(text))
            return ShopAddressError.Invalid();

        var normalized = text.ToLowerInvariant();
        return Reserved.Contains(normalized) ? ShopAddressError.Reserved() : normalized;
    }

    /// <summary>Single hyphens inside, and at least one letter.</summary>
    [GeneratedRegex(@"\A(?=.*[a-zA-Z])[a-zA-Z0-9]+(-[a-zA-Z0-9]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Format();
}
