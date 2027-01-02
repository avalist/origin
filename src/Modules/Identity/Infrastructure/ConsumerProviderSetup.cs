using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Facebook;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Persistence;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>
/// One authentication handler for each provider that is set up. The handlers send people there and check the answer.
/// They never sign anybody in. The events that the module passes do what follows.
/// </summary>
internal static class ConsumerProviderSetup
{
    private static readonly TimeSpan AttemptTime = TimeSpan.FromMinutes(10);

    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(10);

    public static void AddConsumerProviders(this IHostApplicationBuilder builder, Action<RemoteAuthenticationEvents> events)
    {
        var providers = new ConsumerProviders(builder.Configuration, builder.Environment);
        builder.Services.AddSingleton(providers);
        builder.Services.AddScoped<PendingProviders>();
        // The handlers log codes and tokens, and even their errors repeat texts of the provider, which can name the
        // person. ProviderEvents logs every failure without them.
        builder.Logging.HideCategories(
            "Microsoft.AspNetCore.Authentication.OpenIdConnect", "Microsoft.AspNetCore.Authentication.Facebook");

        var authentication = builder.Services.AddAuthentication();
        foreach (var provider in providers.Registrations)
        {
            var scheme = ConsumerProviders.Scheme(provider.Name);
            if (provider.Name == ConsumerProvider.Facebook)
                authentication.AddFacebook(scheme, options => SetFacebook(options, provider, events));
            else
                authentication.AddOpenIdConnect(scheme, options => SetOpenIdConnect(options, provider, events));
        }
    }

    private static void SetOpenIdConnect(
        OpenIdConnectOptions options, ProviderRegistration provider, Action<RemoteAuthenticationEvents> events)
    {
        SetCommon(options, provider, events);
        options.ClientId = provider.ClientId;
        options.ClientSecret = provider.ClientSecret;
        options.Authority = provider.Authority ?? provider.Name switch
        {
            ConsumerProvider.Google => "https://accounts.google.com",
            ConsumerProvider.Line => "https://access.line.me",
            // Personal, work and school accounts.
            ConsumerProvider.Microsoft => "https://login.microsoftonline.com/common/v2.0",
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider.Name, "Unknown provider.")
        };
        // Only a simulated provider, which exists in Development alone, can be without HTTPS.
        options.RequireHttpsMetadata = provider.Authority is null;
        options.ResponseType = OpenIdConnectResponseType.Code;
        // An answer by form post would come without our Lax cookies.
        options.ResponseMode = OpenIdConnectResponseMode.Query;
        options.UsePkce = true;
        options.DisableTelemetry = true;
        options.MapInboundClaims = false;
        // No provider may end a session here.
        options.RemoteSignOutPath = PathString.Empty;
        options.SignedOutCallbackPath = PathString.Empty;
        options.ProtocolValidator.NonceLifetime = AttemptTime;
        Protect(options.NonceCookie, "nonce");

        options.Scope.Clear();
        options.Scope.Add("openid");
        switch (provider.Name)
        {
            case ConsumerProvider.Google:
                options.Scope.Add("email");
                // Google documents both forms of its issuer.
                options.TokenValidationParameters.ValidIssuers = ["accounts.google.com"];
                break;
            case ConsumerProvider.Microsoft:
                options.Scope.Add("email");
                options.TokenValidationParameters.IssuerValidatorUsingConfiguration = CheckTenantIssuer;
                break;
            case ConsumerProvider.Line:
                // LINE signs ID tokens for websites with the channel secret.
                options.TokenValidationParameters.IssuerSigningKey =
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(provider.ClientSecret));
                break;
            default:
                break;
        }
    }

    private static void SetFacebook(
        FacebookOptions options, ProviderRegistration provider, Action<RemoteAuthenticationEvents> events)
    {
        SetCommon(options, provider, events);
        options.AppId = provider.ClientId;
        options.AppSecret = provider.ClientSecret;
        options.UsePkce = true;
        if (provider.Authority is { } authority)
        {
            options.AuthorizationEndpoint = authority + "/authorize";
            options.TokenEndpoint = authority + "/token";
            options.UserInformationEndpoint = authority + "/userinfo";
        }

        // The least that Facebook gives. We read only the user ID of it.
        options.Scope.Clear();
        options.Scope.Add("public_profile");
        options.Fields.Clear();
        options.Fields.Add("id");
        options.ClaimActions.Clear();
        options.ClaimActions.MapJsonKey(JwtRegisteredClaimNames.Sub, "id");
    }

    private static void SetCommon(
        RemoteAuthenticationOptions options, ProviderRegistration provider, Action<RemoteAuthenticationEvents> events)
    {
        options.CallbackPath = $"{ApiExtensions.BasePath}{ConsumerEndpoints.Path}/providers/{provider.Name}/callback";
        options.SaveTokens = false;
        options.RemoteAuthenticationTimeout = AttemptTime;
        options.BackchannelTimeout = CallTimeout;
        Protect(options.CorrelationCookie, "state");
        events(options.Events);
    }

    /// <summary>The cookies that tie an answer to the browser that started. The handler adds a random ending to the name.</summary>
    private static void Protect(CookieBuilder cookie, string name)
    {
        cookie.Name = $"__Host-origin-{name}.";
        cookie.Path = "/";
        cookie.HttpOnly = true;
        cookie.SecurePolicy = CookieSecurePolicy.Always;
        cookie.SameSite = SameSiteMode.Lax;
    }

    /// <summary>Microsoft's issuer names the tenant of the account, so its published form has a placeholder.</summary>
    private static string CheckTenantIssuer(
        string issuer, SecurityToken token, TokenValidationParameters parameters, BaseConfiguration configuration)
    {
        var expected = configuration?.Issuer;
        if (token is JsonWebToken jwt && jwt.TryGetPayloadValue<string>("tid", out var tenant) && !string.IsNullOrEmpty(tenant))
            expected = expected?.Replace("{tenantid}", tenant, StringComparison.Ordinal);
        if (string.IsNullOrEmpty(issuer) || issuer != expected)
            throw new SecurityTokenInvalidIssuerException("The issuer does not match the tenant.");
        return issuer;
    }
}
