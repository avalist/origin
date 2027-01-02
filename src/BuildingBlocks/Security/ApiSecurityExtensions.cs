using System.Diagnostics.CodeAnalysis;
using System.Net;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Security;

public static class ApiSecurityExtensions
{
    /// <summary>The only origin whose unsafe requests are accepted. Without it, all of them are refused.</summary>
    public const string AdminOriginKey = "Admin:Origin";

    /// <summary>The same for the brand area, whose requests come from the brand portal.</summary>
    public const string BrandOriginKey = "Brand:Origin";

    /// <summary>The storefront. The consumer area accepts only its unsafe requests, and asks for no CSRF token.</summary>
    public const string StorefrontOriginKey = "Storefront:Origin";

    /// <summary>
    /// The rate limit, per client address, of requests that check a secret. The Identity module defines it.
    /// </summary>
    public const string SecretCheckLimit = "auth";

    private const string KnownProxiesKey = "ForwardedHeaders:KnownProxies";

    private const string AdminPath = ApiExtensions.BasePath + "/admin";

    private const string BrandPath = ApiExtensions.BasePath + "/brand";

    private const string ConsumerPath = ApiExtensions.BasePath + "/consumer";

    private const string ProvidersPath = ConsumerPath + "/providers";

    /// <summary>Anyone can ask here. An operator can hide what it answers with, so nothing of it may be cached.</summary>
    private const string PublicPath = ApiExtensions.BasePath + "/public";

    /// <summary>
    /// Whether this request is in the brand area. Every other API request that is not in the consumer area is in the
    /// admin area.
    /// </summary>
    public static bool IsBrandRequest(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return request.Path.StartsWithSegments(BrandPath, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Whether this request is in the area of consumer accounts, where no portal session counts.</summary>
    public static bool IsConsumerRequest(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return request.Path.StartsWithSegments(ConsumerPath, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The address of the storefront. False if it is not set, or not an address of a website.</summary>
    public static bool TryReadStorefront(IConfiguration configuration, [NotNullWhen(true)] out Uri? origin)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return Uri.TryCreate(configuration[StorefrontOriginKey], UriKind.Absolute, out origin)
            && (origin.Scheme == Uri.UriSchemeHttps || origin.Scheme == Uri.UriSchemeHttp);
    }

    /// <summary>
    /// Rate limits, sessions, permissions and cross-site request checks. Call this after
    /// <see cref="ApiExtensions.UseApiProblems"/>, so that their failures have a problem body.
    /// </summary>
    public static IApplicationBuilder UseApiSecurity(this IApplicationBuilder app, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(configuration);

        app.UseProxyAddresses(configuration);
        app.Use((context, next) =>
        {
            // Also covers failures, which the exception handler writes after clearing the headers.
            if (context.Request.Path.StartsWithSegments(AdminPath, StringComparison.OrdinalIgnoreCase)
                || IsBrandRequest(context.Request) || IsConsumerRequest(context.Request))
            {
                context.Response.OnStarting(() =>
                {
                    var headers = context.Response.Headers;
                    if (headers.CacheControl != "private, no-store")
                        headers.CacheControl = "no-store";
                    return Task.CompletedTask;
                });
            }
            else if (context.Request.Path.StartsWithSegments(PublicPath, StringComparison.OrdinalIgnoreCase))
            {
                // A refusal too. A cache that kept it would hide what an operator shows again.
                context.Response.OnStarting(() =>
                {
                    context.Response.Headers.CacheControl = "private, no-store";
                    context.Response.Headers.XContentTypeOptions = "nosniff";
                    return Task.CompletedTask;
                });
            }

            return next(context);
        });
        if (TryReadStorefront(configuration, out var storefront))
        {
            // The address to which a provider returns is built from the request, and behind the storefront that names
            // the API.
            app.Use((context, next) =>
            {
                if (context.Request.Path.StartsWithSegments(ProvidersPath, StringComparison.OrdinalIgnoreCase))
                {
                    context.Request.Scheme = storefront.Scheme;
                    context.Request.Host = HostString.FromUriComponent(storefront);
                }

                return next(context);
            });
        }

        app.UseCookiePolicy();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        var adminOrigin = configuration[AdminOriginKey];
        var brandOrigin = configuration[BrandOriginKey];
        var storefrontOrigin = configuration[StorefrontOriginKey]?.TrimEnd('/');
        return app.Use(async (context, next) =>
        {
            if (IsUnsafeApiRequest(context.Request) && !await IsFromOwnSiteAsync(context))
            {
                context.RequestServices.GetRequiredService<SecurityMetrics>().CsrfRejected();
                await Result.Failure(Error.Forbidden("csrf_invalid", "Reload the page and try again"))
                    .ToHttpResult(() => TypedResults.Ok())
                    .ExecuteAsync(context);
                return;
            }

            await next(context);
        });

        Task<bool> IsFromOwnSiteAsync(HttpContext context)
        {
            if (IsConsumerRequest(context.Request))
                return Task.FromResult(HasOrigin(context.Request, storefrontOrigin));
            return IsFromPortalAsync(context, IsBrandRequest(context.Request) ? brandOrigin : adminOrigin);
        }
    }

    /// <summary>Makes every endpoint of the group need an active session unless it says otherwise.</summary>
    public static TBuilder DenyByDefault<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Finally(endpoint =>
        {
            if (!endpoint.Metadata.Any(item => item is IAuthorizeData or IAllowAnonymous))
                endpoint.Metadata.Add(new AuthorizeAttribute());
        });
        return builder;
    }

    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(Permissions.Policy(permission));

    private static bool IsUnsafeApiRequest(HttpRequest request) =>
        request.Path.StartsWithSegments(ApiExtensions.BasePath, StringComparison.OrdinalIgnoreCase)
        && !HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method)
        && !HttpMethods.IsOptions(request.Method) && !HttpMethods.IsTrace(request.Method);

    private static bool HasOrigin(HttpRequest request, string? allowedOrigin) =>
        !string.IsNullOrEmpty(allowedOrigin)
        && string.Equals(request.Headers.Origin, allowedOrigin, StringComparison.OrdinalIgnoreCase);

    private static async Task<bool> IsFromPortalAsync(HttpContext context, string? allowedOrigin) =>
        HasOrigin(context.Request, allowedOrigin)
        && await context.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(context);

    // The client address decides the rate limit, so a forwarded one is read only from a named proxy.
    private static void UseProxyAddresses(this IApplicationBuilder app, IConfiguration configuration)
    {
        var proxies = configuration.GetSection(KnownProxiesKey).GetChildren().Select(item => item.Value!).ToList();
        if (proxies.Count == 0)
            return;

        var options = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor };
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        foreach (var proxy in proxies)
            options.KnownProxies.Add(IPAddress.Parse(proxy));

        app.UseForwardedHeaders(options);
    }
}
