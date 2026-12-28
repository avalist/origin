using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Security;
using Microsoft.Extensions.DependencyInjection;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Identity;

public sealed class ApiAccessTests(DatabaseFixture database) : DatabaseTest(database)
{
    private static readonly string[] Public =
    [
        "GET /api/v1/admin/auth/csrf", "GET /api/v1/platform/status",
        "POST /api/v1/admin/auth/setup", "POST /api/v1/admin/auth/sign-in"
    ];

    [Fact]
    public async Task EveryEndpointIsDeniedUnlessListedAsPublic()
    {
        await using var api = new AdminApi(Database.App);
        var endpoints = api.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.TrimStart('/').StartsWith("api/v1/", StringComparison.Ordinal))
            .Select(endpoint => (
                Name: $"{endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods[0]} /{endpoint.RoutePattern.RawText!.TrimStart('/')}",
                Open: endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null,
                Guarded: endpoint.Metadata.GetMetadata<IAuthorizeData>() is not null))
            .ToList();

        Assert.Equal(Public, endpoints.Where(item => item.Open).Select(item => item.Name).Order(StringComparer.Ordinal));
        var closed = endpoints.Where(item => !item.Open).ToList();
        Assert.Equal(21, closed.Count);
        Assert.All(closed, item => Assert.True(item.Guarded, item.Name));
        foreach (var (name, _, _) in closed)
        {
            var path = name[(name.IndexOf(AdminApi.Base, StringComparison.Ordinal) + AdminApi.Base.Length)..]
                .Replace("{id:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal);
            var browser = api.Browser();
            var body = new { code = "000000" };
            using var response = name.Split(' ')[0] switch
            {
                "GET" => await browser.RawGetAsync(path),
                "PUT" => await browser.PutAsync(path, body),
                _ => await browser.PostAsync(path, body)
            };
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{name}: {(int)response.StatusCode}");
            Assert.Contains("authentication_required", await response.Content.ReadAsStringAsync(CancellationToken), StringComparison.Ordinal);
            Assert.True(response.Headers.CacheControl!.NoStore, name);
        }
    }

    [Fact]
    public async Task AnEndpointWithNoAccessRuleNeedsAnActiveSession()
    {
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder.WebHost.UseTestServer();
        builder.Services.AddRouting();
        await using var app = builder.Build();
        var api = app.MapApi().DenyByDefault();
        api.MapGet("/silent", () => "");
        api.MapGet("/open", () => "").AllowAnonymous();
        api.MapGet("/named", () => "").RequirePermission(Permissions.AuditRead);

        var rules = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints).Cast<RouteEndpoint>()
            .ToDictionary(
                endpoint => endpoint.RoutePattern.RawText!,
                endpoint => string.Join(',', endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(rule => rule.Policy ?? "default")));

        Assert.Equal("default", rules["/api/v1/silent"]);
        Assert.Equal("", rules["/api/v1/open"]);
        Assert.Equal("permission:audit.read", rules["/api/v1/named"]);
    }

    [Theory]
    [InlineData("10.0.0.1", HttpStatusCode.Unauthorized)]
    [InlineData("10.0.0.9", HttpStatusCode.TooManyRequests)]
    public async Task AForwardedAddressCountsOnlyFromAConfiguredProxy(string connectingAddress, HttpStatusCode expected)
    {
        await using var api = new AdminApi(Database.App, configure: builder => builder
            .UseSetting("ForwardedHeaders:KnownProxies:0", "10.0.0.1")
            .ConfigureTestServices(services => services.AddSingleton<IStartupFilter>(new ConnectingFrom(connectingAddress))));
        var browser = api.Browser();
        var token = await browser.CsrfTokenAsync();
        var body = new { email = "nobody@example.test", password = AdminApi.Password };

        // More requests than one address may send, each naming a different client.
        HttpStatusCode last = default;
        foreach (var client in Enumerable.Range(1, 21))
        {
            using var response = await browser.PostAsync(
                "auth/sign-in", body, token, AdminApi.Origin, forwardedFor: $"192.0.2.{client}");
            last = response.StatusCode;
        }

        Assert.Equal(expected, last);
    }

    /// <summary>The test server has no network, so this sets the address the request arrives from.</summary>
    private sealed class ConnectingFrom(string address) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse(address);
                return following(context);
            });
            next(app);
        };
    }

    [Fact]
    public async Task UnsafeRequestsNeedTheAdminOriginAndAValidToken()
    {
        await using var api = new AdminApi(Database.App);
        var browser = api.Browser();
        var token = await browser.CsrfTokenAsync();
        var body = new { email = "nobody@example.test", password = AdminApi.Password };

        foreach (var (csrf, origin) in new (string?, string?)[]
                 {
                     (null, AdminApi.Origin), ("wrong", AdminApi.Origin), (token, null), (token, "null"),
                     (token, "http://localhost:3000"), (token, "http://localhost:3001")
                 })
        {
            using var refused = await browser.PostAsync("auth/sign-in", body, csrf, origin);
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
            Assert.Contains("csrf_invalid", await refused.Content.ReadAsStringAsync(CancellationToken), StringComparison.Ordinal);
        }

        using var accepted = await browser.PostAsync("auth/sign-in", body, token, AdminApi.Origin);
        Assert.Equal(HttpStatusCode.Unauthorized, accepted.StatusCode);
    }

    [Fact]
    public async Task ATokenFromBeforeASignInStepStopsWorking()
    {
        await using var api = new AdminApi(Database.App);
        var user = await api.EnrolledAsync();
        var browser = api.Browser();
        var anonymous = await browser.CsrfTokenAsync();
        await browser.ExpectAsync(HttpStatusCode.OK, "auth/sign-in", new { email = user.Email, password = user.Password });

        using var response = await browser.PostAsync(
            "auth/verify-code", new { code = api.Clock.Code(user.Secret) }, anonymous, AdminApi.Origin);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("https")]
    [InlineData("http")]
    public async Task CookiesAreSecureHostOnlyAndHiddenFromScripts(string scheme)
    {
        await using var api = new AdminApi(Database.App);
        var code = await api.AddAsync();
        var browser = api.Browser(scheme);

        await browser.CsrfTokenAsync();
        AssertProtected(Assert.Single(browser.LastSetCookies), "__Host-origin-admin-csrf");
        // Over plain HTTP the client does not send the Secure cookie back, so only the cookie itself is checked there.
        if (scheme == "https")
        {
            await browser.ExpectAsync(HttpStatusCode.OK, "auth/setup", new { email = "operator@example.test", setupCode = code });
            AssertProtected(Assert.Single(browser.LastSetCookies), "__Host-origin-admin");
        }
    }

    private static void AssertProtected(string cookie, string name)
    {
        Assert.StartsWith(name + "=", cookie, StringComparison.Ordinal);
        foreach (var attribute in (string[])["; path=/", "; secure", "; samesite=strict", "; httponly"])
            Assert.Contains(attribute, cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("domain=", cookie, StringComparison.OrdinalIgnoreCase);
    }
}
