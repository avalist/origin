using System.Net;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Identity;

/// <summary>How the accounts of brand users are set up, told apart and managed from the server.</summary>
public sealed class BrandAccountTests(DatabaseFixture database) : DatabaseTest(database)
{
    private const string Email = "owner@example.test";

    [Fact]
    public async Task ANewAddressSetsUpWithoutATypedCodeAndThenIsReady()
    {
        await using var api = new AdminApi(Database.App);
        Assert.Equal(BrandAccountState.New, await StateAsync(api, Email));
        var browser = api.Browser(Area.Brand);

        Assert.True(await api.StartBrandSetupAsync(browser, $" {Email} "));
        // Opening the link again, after an interrupted setup, starts over.
        Assert.True(await api.StartBrandSetupAsync(browser, Email));
        Assert.Equal(BrandAccountState.New, await StateAsync(api, Email));
        Assert.Equal("setup", (await browser.GetAsync("auth/session")).GetProperty("stage").GetString());
        var enrollment = await browser.GetAsync("auth/enrollment");
        Assert.True(enrollment.GetProperty("needsPassword").GetBoolean());
        var completed = await browser.ExpectAsync(HttpStatusCode.OK, "auth/enrollment",
            new { code = api.Clock.Code(enrollment.GetProperty("secret").GetString()!), password = AdminApi.Password });

        Assert.Equal("active", completed.GetProperty("stage").GetString());
        Assert.Equal(10, completed.GetProperty("recoveryCodes").GetArrayLength());
        Assert.Equal(BrandAccountState.Ready, await StateAsync(api, "OWNER@example.test"));
        Assert.False(await api.StartBrandSetupAsync(api.Browser(Area.Brand), Email));
        Assert.Equal(["1 0"], await QueryAsync("""
            SELECT concat_ws(' ', (SELECT count(*) FROM identity.users), (SELECT count(*) FROM identity.user_roles))
            """));
        Assert.Equal(
            ["brand_user brand_user brand_user.authenticator_enrolled", "brand_user brand_user brand_user.signed_in"],
            await QueryAsync("SELECT concat_ws(' ', actor_type, target_type, action) FROM audit.records ORDER BY action"));
    }

    [Fact]
    public async Task AResetAccountNeedsTheSetupCodeFromTheServerCommand()
    {
        await using var api = new AdminApi(Database.App);
        var user = await api.EnrolledAsync(Email, Area.Brand);

        var reset = await api.ManageAsync(accounts => accounts.ResetAsync(AdminApi.Command(Email), CancellationToken));
        Assert.True(reset.TryGetValue(out var issued));

        Assert.Equal(BrandAccountState.Reset, await StateAsync(api, Email));
        Assert.False(await api.StartBrandSetupAsync(api.Browser(Area.Brand), Email));
        var body = new { email = Email, setupCode = issued.Code };
        // The code belongs to a brand account, so the admin area refuses it.
        await api.Browser().RefusedAsync(HttpStatusCode.Unauthorized, "sign_in_failed", "auth/setup", body);
        var browser = api.Browser(Area.Brand);
        await browser.ExpectAsync(HttpStatusCode.OK, "auth/setup", body);
        var secret = (await browser.GetAsync("auth/enrollment")).GetProperty("secret").GetString()!;
        await browser.ExpectAsync(HttpStatusCode.OK, "auth/enrollment",
            new { code = api.Clock.Code(secret), password = AdminApi.Password });
        Assert.NotEqual(user.Secret, secret);
        Assert.Equal(BrandAccountState.Ready, await StateAsync(api, Email));
        Assert.Equal(["server_command brand_user brand_user.reset"], await QueryAsync(
            "SELECT concat_ws(' ', actor_type, target_type, action) FROM audit.records WHERE action LIKE '%.reset'"));
    }

    [Fact]
    public async Task OperatorAndRevokedAccountsAreUnavailableInTheBrandArea()
    {
        await using var api = new AdminApi(Database.App);
        var operatorCode = await api.AddAsync("operator@example.test");
        await api.EnrolledAsync(Email, Area.Brand);
        await api.ManageAsync(accounts => accounts.RevokeAsync(AdminApi.Command(Email), CancellationToken));

        foreach (var email in (string[])["operator@example.test", Email])
        {
            Assert.Equal(BrandAccountState.Unavailable, await StateAsync(api, email));
            Assert.False(await api.StartBrandSetupAsync(api.Browser(Area.Brand), email));
        }

        await api.Browser(Area.Brand).RefusedAsync(HttpStatusCode.Unauthorized, "sign_in_failed", "auth/setup",
            new { email = "operator@example.test", setupCode = operatorCode });
        Assert.Equal(["brand_user.revoked"], await QueryAsync(
            "SELECT action FROM audit.records WHERE action LIKE '%.revoked'"));
    }

    [Fact]
    public async Task ParallelStartsForOneNewAddressMakeOneAccount()
    {
        await using var api = new AdminApi(Database.App);

        // Repeated, because a race may not show on the first attempt.
        foreach (var round in Enumerable.Range(0, 3))
        {
            var email = $"staff{round}@example.test";
            var started = await Task.WhenAll(Enumerable.Range(0, 4)
                .Select(_ => api.StartBrandSetupAsync(api.Browser(Area.Brand), email)));

            Assert.All(started, Assert.True);
        }

        Assert.Equal(["3 3"], await QueryAsync("""
            SELECT concat_ws(' ', (SELECT count(*) FROM identity.users), (SELECT count(*) FROM identity.setup_codes))
            """));
    }

    [Fact]
    public async Task AddressesAreGivenForTheAccountsThatExist()
    {
        await using var api = new AdminApi(Database.App);
        await api.EnrolledAsync(Email, Area.Brand);
        var id = Guid.Parse(Assert.Single(await QueryAsync("SELECT id::text FROM identity.users")));

        var found = await api.BrandAccountsAsync(
            accounts => accounts.FindEmailsAsync([id, Guid.CreateVersion7()], CancellationToken));

        Assert.Equal([KeyValuePair.Create(id, Email)], found);
    }

    private static Task<BrandAccountState> StateAsync(AdminApi api, string email) =>
        api.BrandAccountsAsync(accounts => accounts.FindStateAsync(email, CancellationToken));

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
