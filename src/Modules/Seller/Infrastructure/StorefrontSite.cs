using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Security;

namespace Origin.Modules.Seller.Infrastructure;

/// <summary>Where the public shop pages are.</summary>
internal sealed class StorefrontSite
{
    public const string OriginKey = ApiSecurityExtensions.StorefrontOriginKey;

    /// <summary>Without a slash at the end. Null if the storefront's address is not set.</summary>
    public string? Origin { get; }

    /// <summary>Stops the host at startup if the pages would not be encrypted outside Development.</summary>
    public StorefrontSite(IConfiguration configuration, IHostEnvironment environment)
    {
        var origin = configuration[OriginKey]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(origin))
            return;

        if (!environment.IsDevelopment() && !origin.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Outside Development, '{OriginKey}' must use HTTPS.");

        Origin = origin;
    }

    /// <summary>Null if the storefront's address is not set.</summary>
    public string? ShopLink(string slug) => Origin is null ? null : $"{Origin}/{slug}";
}
