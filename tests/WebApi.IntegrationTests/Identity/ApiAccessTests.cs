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
        "GET /api/v1/admin/auth/csrf", "GET /api/v1/brand/auth/csrf",
        "GET /api/v1/consumer/providers/{provider}/start", "GET /api/v1/consumer/sign-in",
        "GET /api/v1/platform/status",
        "GET /api/v1/public/brands/{brandId:guid}/products/{productId:guid}/images/{imageId:guid}",
        "GET /api/v1/public/brands/{brandId:guid}/storefront/images/{imageId:guid}",
        "GET /api/v1/public/campaigns",
        "GET /api/v1/public/new-releases",
        "GET /api/v1/public/products",
        "GET /api/v1/public/shops/{slug}",
        "GET /api/v1/public/shops/{slug}/channels/{channelId:guid}/visit",
        "GET /api/v1/public/shops/{slug}/products/{productId:guid}",
        "GET /api/v1/public/shops/{slug}/products/{productId:guid}/channels/{channelId:guid}/visit",
        "GET /api/v1/public/shops/{slug}/products/{productId:guid}/related",
        "POST /api/v1/admin/auth/setup", "POST /api/v1/admin/auth/sign-in",
        "POST /api/v1/brand/auth/setup", "POST /api/v1/brand/auth/sign-in",
        "POST /api/v1/brand/invitations/open", "POST /api/v1/brand/invitations/start-setup",
        "POST /api/v1/consumer/accounts", "POST /api/v1/consumer/sign-in/code", "POST /api/v1/consumer/sign-in/verify"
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
        Assert.Equal(150, closed.Count);
        Assert.All(closed, item => Assert.True(item.Guarded, item.Name));
        foreach (var (name, _, _) in closed.Where(item => item.Name.Contains(ConsumerBrowser.Base, StringComparison.Ordinal)))
        {
            var path = name[(name.IndexOf(ConsumerBrowser.Base, StringComparison.Ordinal) + ConsumerBrowser.Base.Length)..]
                .Replace("{provider}", "google", StringComparison.Ordinal)
                .Replace("{productId:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)
                .Replace("{brandId:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal);
            using var response = name.Split(' ')[0] switch
            {
                "GET" => await api.Visitor().RawGetAsync(path),
                "PUT" => await api.Visitor().PutAsync(path),
                "DELETE" => await api.Visitor().DeleteAsync(path),
                _ => await api.Visitor().PostAsync(path)
            };
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{name}: {(int)response.StatusCode}");
            Assert.True(response.Headers.CacheControl!.NoStore, name);
        }

        foreach (var (name, _, _) in closed.Where(item => !item.Name.Contains(ConsumerBrowser.Base, StringComparison.Ordinal)))
        {
            var area = name.Contains(AdminApi.BrandBase, StringComparison.Ordinal) ? Area.Brand : Area.Admin;
            var prefix = AdminApi.BaseOf(area);
            var path = name[(name.IndexOf(prefix, StringComparison.Ordinal) + prefix.Length)..]
                .Replace("{id:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)
                .Replace("{brandId:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)
                .Replace("{productId:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)
                .Replace("{invitationId:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)
                .Replace("{submissionId:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)
                .Replace("{channelId:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)
                .Replace("{fileId:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)
                .Replace("{imageId:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)
                .Replace("{revisionId:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)
                .Replace("{actionId:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)
                .Replace("{termId:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal);
            var browser = api.Browser(area);
            var body = new { code = "000000" };
            using var response = name.Split(' ')[0] switch
            {
                "GET" => await browser.RawGetAsync(path),
                "PUT" => await browser.PutAsync(path, body),
                "DELETE" => await browser.DeleteAsync(path),
                "POST" when path.EndsWith("/images", StringComparison.Ordinal) =>
                    await browser.PostAsync(path, new MultipartFormDataContent()),
                _ => await browser.PostAsync(path, body)
            };
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{name}: {(int)response.StatusCode}");
            Assert.Contains("authentication_required", await response.Content.ReadAsStringAsync(CancellationToken), StringComparison.Ordinal);
            Assert.True(response.Headers.CacheControl!.NoStore, name);
        }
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

    [Theory]
    [InlineData(Area.Admin, "http://localhost:3001")]
    [InlineData(Area.Brand, "http://localhost:3002")]
    public async Task UnsafeRequestsNeedTheOriginOfTheirAreaAndAValidToken(Area area, string otherPortal)
    {
        await using var api = new AdminApi(Database.App);
        var browser = api.Browser(area);
        var token = await browser.CsrfTokenAsync();
        var body = new { email = "nobody@example.test", password = AdminApi.Password };

        foreach (var (csrf, origin) in new (string?, string?)[]
                 {
                     (null, AdminApi.OriginOf(area)), ("wrong", AdminApi.OriginOf(area)), (token, null), (token, "null"),
                     (token, "http://localhost:3000"), (token, otherPortal)
                 })
        {
            using var refused = await browser.PostAsync("auth/sign-in", body, csrf, origin);
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
            Assert.Contains("csrf_invalid", await refused.Content.ReadAsStringAsync(CancellationToken), StringComparison.Ordinal);
        }

        using var accepted = await browser.PostAsync("auth/sign-in", body, token, AdminApi.OriginOf(area));
        Assert.Equal(HttpStatusCode.Unauthorized, accepted.StatusCode);
    }

    [Fact]
    public async Task WithoutABrandOriginEveryUnsafeBrandRequestIsRefused()
    {
        await using var api = new AdminApi(Database.App,
            configure: builder => builder.UseSetting(ApiSecurityExtensions.BrandOriginKey, ""));
        var browser = api.Browser(Area.Brand);

        await browser.RefusedAsync(HttpStatusCode.Forbidden, "csrf_invalid", "auth/sign-in",
            new { email = "nobody@example.test", password = AdminApi.Password });
    }

    [Fact]
    public async Task UnsafeConsumerRequestsNeedTheOriginOfTheStorefront()
    {
        await using var api = new AdminApi(Database.App);
        var body = new { email = "nobody@example.test" };

        foreach (var origin in (string?[])[null, "null", AdminApi.Origin, AdminApi.BrandOrigin])
        {
            using var refused = await api.Visitor().PostAsync("sign-in/code", body, origin);
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
            Assert.Contains("csrf_invalid", await refused.Content.ReadAsStringAsync(CancellationToken), StringComparison.Ordinal);
        }

        await using var unset = new AdminApi(Database.App,
            configure: builder => builder.UseSetting(ApiSecurityExtensions.StorefrontOriginKey, ""));
        await unset.Visitor().RefusedAsync(HttpStatusCode.Forbidden, "csrf_invalid", "sign-in/code", body);
    }

    [Theory]
    [InlineData(Area.Admin, Area.Brand)]
    [InlineData(Area.Brand, Area.Admin)]
    public async Task ASessionWorksOnlyInTheAreaItWasStartedIn(Area own, Area other)
    {
        await using var api = new AdminApi(Database.App);
        var browser = await api.SignedInAsync(await api.EnrolledAsync("someone@example.test", own));
        var token = browser.Token!;

        Assert.Equal(HttpStatusCode.OK, await api.StatusWithTokenAsync(token, area: own));
        // Not under its own cookie name, and not renamed to the other area's cookie.
        Assert.Equal(HttpStatusCode.Unauthorized, await api.StatusWithTokenAsync(token, area: other, cookie: own));
        Assert.Equal(HttpStatusCode.Unauthorized, await api.StatusWithTokenAsync(token, area: other, cookie: other));
        if (own == Area.Brand)
        {
            Assert.Equal(HttpStatusCode.Unauthorized,
                await api.StatusWithTokenAsync(token, "audit-records", Area.Admin, Area.Admin));
        }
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
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task CookiesAreSecureHostOnlyAndHiddenFromScripts(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var code = await api.AddAsync();
        var browser = api.Browser(area);

        await browser.CsrfTokenAsync();
        AssertProtected(Assert.Single(browser.LastSetCookies), "__Host-origin-csrf");
        if (area == Area.Admin)
            await browser.ExpectAsync(HttpStatusCode.OK, "auth/setup", new { email = "operator@example.test", setupCode = code });
        else
            Assert.True(await api.StartBrandSetupAsync(browser, "owner@example.test"));
        AssertProtected(Assert.Single(browser.LastSetCookies), AdminApi.SessionCookieOf(area));
    }

    private static void AssertProtected(string cookie, string name)
    {
        Assert.StartsWith(name + "=", cookie, StringComparison.Ordinal);
        foreach (var attribute in (string[])["; path=/", "; secure", "; samesite=strict", "; httponly"])
            Assert.Contains(attribute, cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("domain=", cookie, StringComparison.OrdinalIgnoreCase);
    }
}
