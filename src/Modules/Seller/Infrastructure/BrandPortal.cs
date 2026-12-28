using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Security;

namespace Origin.Modules.Seller.Infrastructure;

/// <summary>Where invitation links lead.</summary>
internal sealed class BrandPortal
{
    private readonly string? _origin;

    /// <summary>Stops the host at startup if the links would not be encrypted outside Development.</summary>
    public BrandPortal(IConfiguration configuration, IHostEnvironment environment)
    {
        var origin = configuration[ApiSecurityExtensions.BrandOriginKey]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(origin))
            return;

        if (!environment.IsDevelopment() && !origin.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Outside Development, '{ApiSecurityExtensions.BrandOriginKey}' must use HTTPS.");

        _origin = origin;
    }

    /// <summary>
    /// Null if the portal's address is not set. The part after <c>#</c> is not sent to servers.
    /// </summary>
    public string? InvitationLink(string token) => _origin is null ? null : $"{_origin}/invitation#{token}";
}
