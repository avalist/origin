using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>How the app is registered with one provider. A class, so that no generated text shows the secret.</summary>
/// <param name="authority">The address of a simulated provider, or null for the real one.</param>
internal sealed class ProviderRegistration(string name, string clientId, string clientSecret, string? authority)
{
    public string Name => name;

    public string ClientId => clientId;

    public string ClientSecret => clientSecret;

    public string? Authority => authority;
}

/// <summary>The providers that are set up. The others are not offered.</summary>
internal sealed class ConsumerProviders
{
    private const string Section = "ConsumerProviders";

    public IReadOnlyList<ProviderRegistration> Registrations { get; }

    public IReadOnlyList<string> Names { get; }

    /// <summary>Stops the host at startup if a provider is set up only in part, or if a simulated one could be trusted.</summary>
    public ConsumerProviders(IConfiguration configuration, IHostEnvironment environment)
    {
        Registrations = [.. ConsumerProvider.All.Select(name => Read(name, configuration, environment)).OfType<ProviderRegistration>()];
        Names = [.. Registrations.Select(registration => registration.Name)];
        // Without it, the address to return to would come from the Host header.
        if (Names.Count > 0 && !ApiSecurityExtensions.TryReadStorefront(configuration, out _))
            throw new InvalidOperationException($"'{Section}' needs '{ApiSecurityExtensions.StorefrontOriginKey}'.");
    }

    public bool IsOffered(string name) => Names.Contains(name);

    /// <summary>The authentication scheme of a provider.</summary>
    public static string Scheme(string name) => "Consumer." + name;

    public static string NameOf(string scheme) => scheme["Consumer.".Length..];

    private static ProviderRegistration? Read(string name, IConfiguration configuration, IHostEnvironment environment)
    {
        // Keys of settings are compared without regard to capital letters.
        var settings = configuration.GetSection($"{Section}:{name}");
        var (id, secret, authority) = (settings["ClientId"], settings["ClientSecret"], settings["Authority"]);
        if (string.IsNullOrWhiteSpace(id) != string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException($"'{settings.Path}' needs both 'ClientId' and 'ClientSecret', or neither.");
        if (!string.IsNullOrWhiteSpace(authority) && !environment.IsDevelopment())
            throw new InvalidOperationException($"'{settings.Path}:Authority' is for Development only.");

        if (string.IsNullOrWhiteSpace(id))
            return null;

        return new ProviderRegistration(name, id, secret!, string.IsNullOrWhiteSpace(authority) ? null : authority.TrimEnd('/'));
    }
}
