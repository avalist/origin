using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Origin.Modules.Seller.Infrastructure;

/// <summary>Where the public shop pages are.</summary>
internal sealed class StorefrontSite
{
    public const string OriginKey = "Storefront:Origin";

    private readonly string? _origin;

    /// <summary>Stops the host at startup if the pages would not be encrypted outside Development.</summary>
    public StorefrontSite(IConfiguration configuration, IHostEnvironment environment)
    {
        var origin = configuration[OriginKey]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(origin))
            return;

        if (!environment.IsDevelopment() && !origin.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Outside Development, '{OriginKey}' must use HTTPS.");

        _origin = origin;
    }

    /// <summary>Null if the storefront's address is not set.</summary>
    public string? ShopLink(string slug) => _origin is null ? null : $"{_origin}/{slug}";
}
