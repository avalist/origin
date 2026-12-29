using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>US-010: the owner accepts one exact version of the seller agreement, through the API.</summary>
public sealed class AgreementTests(DatabaseFixture database) : DatabaseTest(database), IAsyncLifetime
{
    private const string Accept = "agreement/accept";

    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private Operator _ownerAccount = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = new AdminApi(Database.App);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        _brand = await _operator.RegisterBrandAsync();
        await _operator.ApproveAsync("brand_onboarding", brandId: _brand);
        (_ownerAccount, _owner) = await JoinedAsync("owner@example.test", "owner");
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-010-AC01.</summary>
    [Fact]
    public async Task AcceptingRecordsTheExactVersionPersonAndTimeOnce()
    {
        var shown = await _owner.GetAsync("agreement");
        Assert.Contains("ไม่มีผลทางกฎหมาย", shown.Text("text"), StringComparison.Ordinal);
        Assert.Null(shown.Text("acceptedAt"));

        await _owner.ExpectAsync(HttpStatusCode.NoContent, Accept, Shown(shown));
        var acceptedAt = (await _owner.GetAsync("agreement")).Text("acceptedAt");
        Assert.NotNull(acceptedAt);
        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        await _owner.ExpectAsync(HttpStatusCode.NoContent, Accept, Shown(shown));

        Assert.Equal(acceptedAt, (await _owner.GetAsync("agreement")).Text("acceptedAt"));
        Assert.Equal([$"{_brand} 1 {shown.Text("fingerprint")} {_ownerAccount.Email}"], await QueryAsync("""
            SELECT concat_ws(' ', brand_id, agreement_version, fingerprint, email)
            FROM seller.agreement_acceptances JOIN identity.users ON users.id = account_id
            """));
        Assert.Equal([$"brand_user agreement 1 brand {_brand} {_ownerAccount.Email}"], await QueryAsync("""
            SELECT concat_ws(' ', actor_type, target_type, target_id, scope_type, scope_id, email)
            FROM audit.records JOIN identity.users ON users.id::text = actor_id WHERE action = 'agreement.accepted'
            """));
    }

    /// <summary>US-010-AC02.</summary>
    [Fact]
    public async Task OnlyTheCurrentVersionThatWasShownCanBeAccepted()
    {
        var old = await _owner.GetAsync("agreement");
        await _owner.RefusedAsync(HttpStatusCode.BadRequest, "validation_failed", Accept, new { });
        await _owner.RefusedAsync(HttpStatusCode.Conflict, "agreement_changed", Accept,
            new { version = 1, fingerprint = AgreementVersion.FingerprintOf("another text") });

        await using var later = new AdminApi(Database.App, _api.Clock, builder => builder.ConfigureTestServices(
            services => services.AddSingleton(new AgreementVersions(
                [.. AgreementVersions.Released.All, new(2, new(2027, 1, 1), AgreementVersion.FingerprintOf("Two"), false, "Two")]))));
        var owner = await later.SignedInAsync(_ownerAccount);
        await owner.RefusedAsync(HttpStatusCode.Conflict, "agreement_changed", Accept, Shown(old));

        Assert.Empty(await AcceptancesAsync());
    }

    /// <summary>US-010-AC03.</summary>
    [Fact]
    public async Task StaffWithEveryRightCannotReadOrAccept()
    {
        var shown = await _owner.GetAsync("agreement");
        var (_, staff) = await JoinedAsync("staff@example.test", "staff", [.. BrandRights.All]);

        Assert.Equal(HttpStatusCode.Forbidden, await staff.StatusAsync("agreement"));
        await staff.RefusedAsync(HttpStatusCode.Forbidden, "permission_denied", Accept, Shown(shown));

        Assert.Empty(await AcceptancesAsync());
        Assert.Equal(["2"], await QueryAsync(
            "SELECT count(*)::text FROM audit.records WHERE action = 'access.denied' AND actor_type = 'brand_user'"));
    }

    [Fact]
    public async Task APauseStopsAcceptingButNotReading()
    {
        await _operator.PauseAsync("brand_onboarding", _brand);

        var shown = await _owner.GetAsync("agreement");
        await _owner.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", Accept, Shown(shown));

        Assert.Empty(await AcceptancesAsync());
    }

    [Fact]
    public async Task APlaceholderCannotBeAcceptedOutsideDevelopment()
    {
        // Only what the handlers see is changed. A real Production host also needs HTTPS origins and a certificate.
        await using var production = new AdminApi(Database.App, _api.Clock, builder => builder.ConfigureTestServices(
            services => services.AddSingleton<IHostEnvironment>(
                new HostingEnvironment { EnvironmentName = Environments.Production })));
        var owner = await production.SignedInAsync(_ownerAccount);

        var shown = await owner.GetAsync("agreement");
        await owner.RefusedAsync(HttpStatusCode.Forbidden, "agreement_placeholder", Accept, Shown(shown));

        Assert.Empty(await AcceptancesAsync());
    }

    private static object Shown(JsonElement agreement) =>
        new { version = agreement.GetProperty("version").GetInt32(), fingerprint = agreement.Text("fingerprint") };

    private async Task<(Operator Account, AdminBrowser Browser)> JoinedAsync(
        string email, string role, params string[] rights)
    {
        var account = await _api.EnrolledAsync(email, Area.Brand);
        await Database.JoinBrandAsync(_brand, email, role, rights);
        return (account, await _api.SignedInAsync(account));
    }

    private Task<IReadOnlyList<string>> AcceptancesAsync() =>
        QueryAsync("SELECT id::text FROM seller.agreement_acceptances");

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
