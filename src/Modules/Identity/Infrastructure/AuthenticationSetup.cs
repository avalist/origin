using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>The session cookie, access policies, CSRF tokens and the per-address limit.</summary>
internal static class AuthenticationSetup
{
    /// <summary>Any session, whatever its stage.</summary>
    public const string AnySession = "session";

    public const string MfaPending = "stage:mfa_required";
    public const string MayEnroll = "stage:enroll";

    /// <summary>The rate limit of the requests that check a secret.</summary>
    public const string AuthLimit = ApiSecurityExtensions.SecretCheckLimit;

    /// <summary>The rate limit of everything that sends or checks a code of a consumer, or starts a provider.</summary>
    public const string ConsumerLimit = "consumer";

    public const string CsrfHeader = "X-CSRF-Token";

    private const int AuthRequestsPerMinute = 20;

    public static void AddSessionSecurity(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IActorContext, ActorContext>();
        services.AddSingleton<DecoyHash>();
        services.AddScoped<PasswordDecoy>();
        services.AddSingleton<PendingSecrets>();
        services.AddScoped<ConsumerSessions>();
        services.AddAuthentication(SessionAuthentication.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, SessionAuthentication>(SessionAuthentication.SchemeName, null)
            .AddScheme<AuthenticationSchemeOptions, ConsumerAuthentication>(ConsumerAuthentication.SchemeName, null);
        services.AddAuthorization(AddPolicies);

        services.AddAntiforgery(options =>
        {
            options.HeaderName = CsrfHeader;
            // One name for both areas. The token inside is tied to the session of the area that asked for it.
            options.Cookie.Name = "__Host-origin-csrf";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Path = "/";
        });
        // Antiforgery fails on plain HTTP when told to set Secure itself, so the cookie policy adds the flag.
        services.Configure<CookiePolicyOptions>(options => options.Secure = CookieSecurePolicy.Always);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                context.HttpContext.RequestServices.GetRequiredService<SecurityMetrics>().RateLimited();
                return ValueTask.CompletedTask;
            };
            options.AddPolicy(AuthLimit, PerAddress);
            // Counted apart, so that visitors of the storefront cannot use up the limit of the portals.
            options.AddPolicy(ConsumerLimit, PerAddress);
        });
    }

    private static RateLimitPartition<string> PerAddress(HttpContext context) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = AuthRequestsPerMinute,
                Window = TimeSpan.FromMinutes(1)
            });

    private static void AddPolicies(AuthorizationOptions options)
    {
        var mfaRequired = SessionClaims.Name(SessionStage.MfaRequired);
        options.DefaultPolicy = new AuthorizationPolicyBuilder()
            .RequireClaim(SessionClaims.Stage, SessionClaims.Name(SessionStage.Active)).Build();
        options.AddPolicy(AnySession, policy => policy.RequireAuthenticatedUser());
        options.AddPolicy(MfaPending, policy => policy.RequireClaim(SessionClaims.Stage, mfaRequired));
        options.AddPolicy(MayEnroll, policy => policy.RequireClaim(SessionClaims.Stage,
            SessionClaims.Name(SessionStage.Enrolling), SessionClaims.Name(SessionStage.Setup)));
        // Names its scheme, so a portal session never counts here. The other policies use the portals' scheme.
        options.AddPolicy(ConsumerAccess.Policy, policy => policy
            .AddAuthenticationSchemes(ConsumerAuthentication.SchemeName).RequireClaim(ConsumerAuthentication.ConsumerClaim));
        foreach (var permission in Permissions.All)
            options.AddPolicy(Permissions.Policy(permission), policy => policy.RequireClaim(Permissions.ClaimType, permission));
    }
}
