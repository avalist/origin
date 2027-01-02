using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Audit;
using Origin.Modules.Campaigns;
using Origin.Modules.Catalogue;
using Origin.Modules.Content;
using Origin.Modules.Engagement;
using Origin.Modules.Identity;
using Origin.Modules.Notification;
using Origin.Modules.Operations;
using Origin.Modules.Reporting;
using Origin.Modules.Seller;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.ReferenceModule;
using Origin.WebApi.IntegrationTests.ReferenceModule.Features.BrandAccess;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>
/// Who reaches what in a brand. No real endpoint needs a brand right yet, so the reference module's endpoints prove
/// the rules that later slices rely on.
/// </summary>
public sealed class BrandAccessTests(DatabaseFixture database) : DatabaseTest(database)
{
    private static readonly string[] Products = [BrandRights.ProductsManage, BrandRights.ReportsRead];

    [Fact]
    public async Task EachRoleReachesOnlyWhatItHolds()
    {
        await using var setup = await Setup.StartAsync(Database.App);
        var brand = await setup.BrandAsync("Brand A");
        var owner = await setup.MemberAsync("owner@example.test", brand, "owner");
        var staff = await setup.MemberAsync("staff@example.test", brand, "staff", Products);
        var bare = await setup.MemberAsync("bare@example.test", brand, "staff");

        await setup.AssertReachesAsync(owner, ["member", "owner", .. BrandRights.All.Select(right => $"rights/{right}")]);
        await setup.AssertReachesAsync(staff, ["member", .. Products.Select(right => $"rights/{right}")]);
        await setup.AssertReachesAsync(bare, ["member"]);

        await AssertAccessAsync(owner, brand, "Brand A", "owner", BrandRights.All);
        await AssertAccessAsync(staff, brand, "Brand A", "staff", Products);
        await AssertAccessAsync(bare, brand, "Brand A", "staff", []);
    }

    /// <summary>US-007-AC04.</summary>
    [Fact]
    public async Task StaffWithoutTheEvidenceRightAreDeniedAndAudited()
    {
        await using var setup = await Setup.StartAsync(Database.App);
        var brand = await setup.BrandAsync("Brand A");
        var staff = await setup.MemberAsync("staff@example.test", brand, "staff", Products);

        using var response = await setup.GetAsync(staff, $"rights/{BrandRights.EvidenceAccess}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("permission_denied", await response.Content.ReadAsStringAsync(CancellationToken), StringComparison.Ordinal);
        Assert.Equal(
            [$"brand_user endpoint /api/v1/brand/reference/rights/{BrandRights.EvidenceAccess} denied"],
            await QueryAsync("""
                SELECT concat_ws(' ', actor_type, target_type, target_id, outcome)
                FROM audit.records WHERE action = 'access.denied'
                """));
    }

    [Fact]
    public async Task OneBrandSeesNothingOfAnother()
    {
        await using var setup = await Setup.StartAsync(Database.App);
        var first = await setup.BrandAsync("Brand A");
        var second = await setup.BrandAsync("Brand B");
        var ownerA = await setup.MemberAsync("a@example.test", first, "owner");
        var ownerB = await setup.MemberAsync("b@example.test", second, "owner");
        var noteA = await setup.NoteAsync(first, "Note of A");
        var noteB = await setup.NoteAsync(second, "Note of B");

        foreach (var (browser, own, ownText, other) in new[]
                 {
                     (ownerA, noteA, "Note of A", noteB), (ownerB, noteB, "Note of B", noteA)
                 })
        {
            using var found = await setup.GetAsync(browser, $"notes/{own}");
            Assert.Equal(ownText, await found.Content.ReadAsStringAsync(CancellationToken));
            // Another brand's ID looks like an unknown one, and naming that brand changes nothing.
            foreach (var path in (string[])
                     [$"notes/{other}", $"notes/{other}?brandId={second}", $"notes/{Guid.CreateVersion7()}"])
            {
                using var missing = await setup.GetAsync(browser, path);
                Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
                var problem = await missing.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
                Assert.Equal("not_found", problem.GetProperty("code").GetString());
                Assert.DoesNotContain("Note of", problem.GetRawText(), StringComparison.Ordinal);
            }
        }

        await AssertAccessAsync(ownerB, second, "Brand B", "owner", BrandRights.All);
    }

    /// <summary>TF-07-TC05: the next request with the old session.</summary>
    [Fact]
    public async Task RemovalAndAChangeOfRightsApplyToTheNextRequest()
    {
        await using var setup = await Setup.StartAsync(Database.App);
        var brand = await setup.BrandAsync("Brand A");
        var staff = await setup.MemberAsync("staff@example.test", brand, "staff", Products);
        await setup.AssertReachesAsync(staff, ["member", .. Products.Select(right => $"rights/{right}")]);

        await ExecuteAsync($"DELETE FROM seller.membership_rights WHERE \"right\" = '{BrandRights.ReportsRead}'");
        await setup.AssertReachesAsync(staff, ["member", $"rights/{BrandRights.ProductsManage}"]);

        await ExecuteAsync("UPDATE seller.memberships SET ended_at = now()");
        await setup.AssertReachesAsync(staff, []);
        await AssertNoBrandAsync(staff);
    }

    [Fact]
    public async Task AnAccountWithoutABrandReachesOnlyItsOwnAccess()
    {
        await using var setup = await Setup.StartAsync(Database.App);
        var user = await setup.Api.EnrolledAsync("nobody@example.test", Area.Brand);
        var browser = await setup.Api.SignedInAsync(user);

        await setup.AssertReachesAsync(browser, []);
        await AssertNoBrandAsync(browser);
    }

    /// <summary>US-007-AC05.</summary>
    [Fact]
    public async Task AResetEndsEvidenceAccessUntilANewAuthenticatorIsConfirmed()
    {
        await using var setup = await Setup.StartAsync(Database.App);
        var brand = await setup.BrandAsync("Brand A");
        var owner = await setup.MemberAsync("owner@example.test", brand, "owner");

        var reset = await setup.Api.ManageAsync(
            accounts => accounts.ResetAsync(AdminApi.Command("owner@example.test"), CancellationToken));
        Assert.True(reset.TryGetValue(out var issued));

        await AssertSignedOutAsync(setup, owner);
        Assert.Equal(HttpStatusCode.Unauthorized, await owner.StatusAsync("access"));

        var browser = setup.Api.Browser(Area.Brand);
        await browser.ExpectAsync(
            HttpStatusCode.OK, "auth/setup", new { email = "owner@example.test", setupCode = issued.Code });
        await AssertSignedOutAsync(setup, browser);
        var secret = (await browser.GetAsync("auth/enrollment")).GetProperty("secret").GetString()!;
        await browser.ExpectAsync(HttpStatusCode.OK, "auth/enrollment",
            new { code = setup.Api.Clock.Code(secret), password = AdminApi.Password });
        await setup.AssertReachesAsync(browser, Setup.Paths);
    }

    /// <summary>US-007-AC03: a password alone opens nothing, whatever the role.</summary>
    [Fact]
    public async Task APasswordOnlySessionReachesNothing()
    {
        await using var setup = await Setup.StartAsync(Database.App);
        var brand = await setup.BrandAsync("Brand A");
        var user = await setup.Api.EnrolledAsync("member@example.test", Area.Brand);
        await setup.JoinAsync(user.Email, brand, "staff", BrandRights.EvidenceAccess);

        var browser = await setup.Api.PasswordDoneAsync(user);

        await AssertSignedOutAsync(setup, browser);
        Assert.Equal(HttpStatusCode.Unauthorized, await browser.StatusAsync("access"));
    }

    /// <summary>
    /// US-007-AC03. Signing in cannot give such a session today. The sensitive right checks the authenticator itself,
    /// so that a later sign-in change cannot open evidence unnoticed.
    /// </summary>
    [Fact]
    public async Task EvidenceNeedsAnAuthenticatorEvenInAnActiveSession()
    {
        await using var setup = await Setup.StartAsync(Database.App);
        var brand = await setup.BrandAsync("Brand A");
        var owner = await setup.MemberAsync("owner@example.test", brand, "owner");

        await ExecuteAsync("UPDATE identity.users SET two_factor_enabled = false");

        await setup.AssertReachesAsync(owner,
        [
            "member", "owner",
            .. BrandRights.All.Where(right => right != BrandRights.EvidenceAccess).Select(right => $"rights/{right}")
        ]);
    }

    /// <summary>TF-07-TC02, TC04 and TC07, checked against every endpoint of both hosts.</summary>
    [Fact]
    public async Task EveryBrandEndpointStatesItsAccessAndTakesNoBrandId()
    {
        await using var setup = await Setup.StartAsync(Database.App);
        var real = BrandEndpoints(setup.Api.Services);
        var reference = BrandEndpoints(setup.Services).Where(item => item.Route.Contains(BrandAccessEndpoint.Path)).ToList();

        // Sign-in needs no brand. Add to this list only what an account without a brand must reach.
        Assert.Equal(
            [
                "GET /api/v1/brand/access", "GET /api/v1/brand/auth/csrf", "GET /api/v1/brand/auth/enrollment",
                "GET /api/v1/brand/auth/session", "POST /api/v1/brand/auth/enrollment",
                "POST /api/v1/brand/auth/recovery-code", "POST /api/v1/brand/auth/setup",
                "POST /api/v1/brand/auth/sign-in", "POST /api/v1/brand/auth/sign-out",
                "POST /api/v1/brand/auth/verify-code", "POST /api/v1/brand/invitations/accept",
                "POST /api/v1/brand/invitations/open", "POST /api/v1/brand/invitations/start-setup"
            ],
            real.Where(item => !item.HasRule).Select(item => $"{item.Method} {item.Route}").Order(StringComparer.Ordinal));
        Assert.All(reference, item => Assert.True(item.HasRule, item.Route));

        // Every one here needs a test with two brands, here, in TeamTests, VerificationTests, ChannelTests, Catalogue, Campaigns or
        // Engagement.
        Assert.Equal(
            [
                "/api/v1/brand/campaigns/images/{imageId:guid}",
                "/api/v1/brand/campaigns/{id:guid}", "/api/v1/brand/campaigns/{id:guid}",
                "/api/v1/brand/campaigns/{id:guid}", "/api/v1/brand/campaigns/{id:guid}/cancel",
                "/api/v1/brand/campaigns/{id:guid}/send", "/api/v1/brand/campaigns/{id:guid}/take-back",
                "/api/v1/brand/channels/{id:guid}", "/api/v1/brand/channels/{id:guid}",
                "/api/v1/brand/products/{id:guid}", "/api/v1/brand/products/{id:guid}",
                "/api/v1/brand/products/{id:guid}/images",
                "/api/v1/brand/products/{id:guid}/images/{imageId:guid}",
                "/api/v1/brand/products/{id:guid}/images/{imageId:guid}",
                "/api/v1/brand/products/{id:guid}/publish",
                "/api/v1/brand/products/{id:guid}/revisions", "/api/v1/brand/products/{id:guid}/revisions/{revisionId:guid}",
                "/api/v1/brand/products/{id:guid}/revisions/{revisionId:guid}/images/{imageId:guid}",
                "/api/v1/brand/products/{id:guid}/revisions/{revisionId:guid}/offers",
                "/api/v1/brand/products/{id:guid}/unpublish", "/api/v1/brand/products/{productId:guid}/campaign-use",
                "/api/v1/brand/reference/notes/{id:guid}", "/api/v1/brand/storefront/images/{imageId:guid}",
                "/api/v1/brand/storefront/images/{imageId:guid}",
                "/api/v1/brand/storefront/products/{productId:guid}/cover", "/api/v1/brand/team/invitations/{id:guid}/resend",
                "/api/v1/brand/team/invitations/{id:guid}/revoke", "/api/v1/brand/team/members/{id:guid}/revoke",
                "/api/v1/brand/team/members/{id:guid}/rights", "/api/v1/brand/updates/{id:guid}",
                "/api/v1/brand/updates/{id:guid}", "/api/v1/brand/verification/draft/files/{id:guid}",
                "/api/v1/brand/verification/files/{id:guid}"
            ],
            real.Concat(reference).Select(item => item.Route).Where(route => route.Contains('{'))
                .Order(StringComparer.Ordinal));
        Assert.DoesNotContain(real.Concat(reference), item => item.Route.Contains("brandId", StringComparison.OrdinalIgnoreCase));
    }

    private static List<(string Method, string Route, bool HasRule)> BrandEndpoints(IServiceProvider services) =>
        [.. services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.TrimStart('/').StartsWith("api/v1/brand/", StringComparison.Ordinal))
            .Select(endpoint => (
                endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods[0],
                "/" + endpoint.RoutePattern.RawText!.TrimStart('/'),
                endpoint.Metadata.GetMetadata<BrandAccessAttribute>() is not null))];

    private static async Task AssertSignedOutAsync(Setup setup, AdminBrowser browser)
    {
        foreach (var path in Setup.Paths)
        {
            using var response = await setup.GetAsync(browser, path);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{path}: {(int)response.StatusCode}");
        }
    }

    private static async Task AssertAccessAsync(
        AdminBrowser browser, Guid brandId, string name, string role, IReadOnlyList<string> rights)
    {
        var access = await browser.GetAsync("access");
        Assert.Equal(brandId, access.GetProperty("brand").GetProperty("id").GetGuid());
        Assert.Equal(name, access.GetProperty("brand").GetProperty("name").GetString());
        Assert.Equal(role, access.GetProperty("role").GetString());
        Assert.Equal(rights, access.GetProperty("rights").EnumerateArray().Select(item => item.GetString()!));
    }

    private static async Task AssertNoBrandAsync(AdminBrowser browser)
    {
        var access = await browser.GetAsync("access");
        Assert.Equal("""{"brand":null,"role":null,"rights":[]}""", access.GetRawText());
    }

    private Task ExecuteAsync(string sql) => DatabaseFixture.ExecuteAsync(Database.App, sql);

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);

    /// <summary>
    /// The real API, where accounts sign in, and a second host that serves the reference brand endpoints behind the
    /// same security on the same database.
    /// </summary>
    private sealed class Setup : IAsyncDisposable
    {
        private readonly string _connectionString;
        private readonly WebApplication _reference;

        private Setup(string connectionString, AdminApi api, WebApplication reference)
        {
            _connectionString = connectionString;
            Api = api;
            _reference = reference;
        }

        public static IReadOnlyList<string> Paths { get; } =
            ["member", "owner", .. BrandRights.All.Select(right => $"rights/{right}")];

        public AdminApi Api { get; }

        public IServiceProvider Services => _reference.Services;

        public static async Task<Setup> StartAsync(string connectionString)
        {
            var api = new AdminApi(connectionString);
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Development });
            builder.WebHost.UseTestServer();
            builder.Configuration.AddInMemoryCollection([new("ConnectionStrings:businessdb", connectionString)]);
            builder.Services.AddSingleton<TimeProvider>(api.Clock);
            IModule[] modules =
            [
                new IdentityModule(), new AuditModule(), new OperationsModule(), new NotificationModule(), new SellerModule(),
                new CatalogueModule(), new ContentModule(), new ReportingModule(), new CampaignsModule(), new EngagementModule(), new ReferenceTestModule()
            ];
            foreach (var module in modules)
                module.Register(builder);
            builder.Services.AddMessaging([.. modules.Select(module => module.Assembly)]);
            builder.Services.AddApiConventions();

            var app = builder.Build();
            app.UseApiProblems();
            app.UseApiSecurity(app.Configuration);
            var group = app.MapApi().DenyByDefault();
            foreach (var module in modules)
                module.MapEndpoints(group);

            await app.StartAsync(TestContext.Current.CancellationToken);
            return new Setup(connectionString, api, app);
        }

        public async Task<Guid> BrandAsync(string name)
        {
            var id = Guid.CreateVersion7();
            await DatabaseFixture.ExecuteAsync(_connectionString, $"""
                INSERT INTO seller.brands (id, name, categories, created_at, version)
                VALUES ('{id}', '{name}', ARRAY['coffee'], now(), 1)
                """);
            return id;
        }

        /// <summary>Puts an account in a brand, as accepting an invitation will.</summary>
        public async Task JoinAsync(string email, Guid brandId, string role, params string[] rights)
        {
            var id = Guid.CreateVersion7();
            await DatabaseFixture.ExecuteAsync(_connectionString, $"""
                INSERT INTO seller.memberships (id, brand_id, account_id, role, started_at, version)
                SELECT '{id}', '{brandId}', u.id, '{role}', now(), 1 FROM identity.users u WHERE u.email = '{email}'
                """);
            foreach (var right in rights)
            {
                await DatabaseFixture.ExecuteAsync(_connectionString, $"""
                    INSERT INTO seller.membership_rights (brand_id, membership_id, "right")
                    VALUES ('{brandId}', '{id}', '{right}')
                    """);
            }
        }

        /// <summary>A signed-in browser of a new account that belongs to the brand.</summary>
        public async Task<AdminBrowser> MemberAsync(string email, Guid brandId, string role, params string[] rights)
        {
            var user = await Api.EnrolledAsync(email, Area.Brand);
            await JoinAsync(email, brandId, role, rights);
            return await Api.SignedInAsync(user);
        }

        public async Task<Guid> NoteAsync(Guid brandId, string text)
        {
            var id = Guid.CreateVersion7();
            await DatabaseFixture.ExecuteAsync(_connectionString,
                $"INSERT INTO reference.brand_notes (brand_id, id, text) VALUES ('{brandId}', '{id}', '{text}')");
            return id;
        }

        /// <summary>Calls a reference endpoint with the browser's session.</summary>
        public async Task<HttpResponseMessage> GetAsync(AdminBrowser browser, string path)
        {
            using var client = _reference.GetTestClient();
            using var request = new HttpRequestMessage(
                HttpMethod.Get, new Uri($"https://localhost{ApiExtensions.BasePath}{BrandAccessEndpoint.Path}/{path}"));
            request.Headers.Add("Cookie", $"{AdminApi.SessionCookieOf(Area.Brand)}={browser.Token}");
            return await client.SendAsync(request, TestContext.Current.CancellationToken);
        }

        /// <summary>The member, owner and right endpoints that answer. Every other one must refuse as not permitted.</summary>
        public async Task AssertReachesAsync(AdminBrowser browser, IReadOnlyList<string> expected)
        {
            foreach (var path in Paths)
            {
                using var response = await GetAsync(browser, path);
                var status = expected.Contains(path) ? HttpStatusCode.NoContent : HttpStatusCode.Forbidden;
                Assert.True(response.StatusCode == status, $"{path}: {(int)response.StatusCode}");
            }
        }

        public async ValueTask DisposeAsync()
        {
            await _reference.DisposeAsync();
            await Api.DisposeAsync();
        }
    }
}
