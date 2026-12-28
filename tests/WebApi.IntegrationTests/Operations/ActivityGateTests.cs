using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Stages;
using Origin.WebApi.IntegrationTests.Seller;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;

namespace Origin.WebApi.IntegrationTests.Operations;

/// <summary>TF-22: operators change stages in one API instance, and another instance is asked for the activity.</summary>
public sealed class ActivityGateTests(DatabaseFixture database) : DatabaseTest(database), IAsyncLifetime
{
    private AdminApi _admin = null!;
    private AdminBrowser _operator = null!;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _admin = new AdminApi(Database.App);
        _operator = await _admin.SignedInAsync(await _admin.EnrolledAsync());
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _admin.DisposeAsync();
        await DisposeAsync();
    }

    [Fact]
    public async Task EveryActivityIsDeniedUntilItIsApproved()
    {
        await using var api = await ActivityApi.StartAsync(Database.App);

        foreach (var activity in Activity.All)
        {
            await api.DeniesAsync(activity.Code, "not_approved");
            await _operator.ApproveAsync(activity.Code);
            await api.AllowsAsync(activity.Code);
        }
    }

    [Fact]
    public async Task APauseAppliesToTheNextRequestAndReopeningRestoresTheApproval()
    {
        await using var api = await ActivityApi.StartAsync(Database.App);
        await _operator.ApproveAsync("visitor_events");
        await api.AllowsAsync("visitor_events");

        await _operator.PauseAsync("visitor_events");
        await api.DeniesAsync("visitor_events", "paused");

        await _operator.ReopenAsync("visitor_events", version: 2);
        await api.AllowsAsync("visitor_events");
    }

    [Fact]
    public async Task ARevokedApprovalDeniesEvenAfterAPauseIsLifted()
    {
        await using var api = await ActivityApi.StartAsync(Database.App);
        await _operator.ApproveAsync("visitor_events");
        await _operator.PauseAsync("visitor_events");
        await _operator.RevokeAsync("visitor_events", version: 2);
        await _operator.ReopenAsync("visitor_events", version: 3);

        await api.DeniesAsync("visitor_events", "revoked");
        await _operator.ApproveAsync("visitor_events", version: 4);
        await api.AllowsAsync("visitor_events");
    }

    [Fact]
    public async Task AnApprovalIsValidThroughItsLastDayInThailand()
    {
        var lastDay = new DateOnly(2030, 6, 15);
        await _operator.ApproveAsync("visitor_events", endsOn: lastDay);
        // Midnight in Thailand is 17:00 UTC.
        var midnight = new DateTimeOffset(2030, 6, 15, 17, 0, 0, TimeSpan.Zero);

        await using var before = await ActivityApi.StartAsync(Database.App, clock: new StoppedClock(midnight.AddSeconds(-1)));
        await before.AllowsAsync("visitor_events");
        await using var after = await ActivityApi.StartAsync(Database.App, clock: new StoppedClock(midnight));
        await after.DeniesAsync("visitor_events", "expired");
    }

    [Fact]
    public async Task ABrandApprovalCoversOnlyThatBrand()
    {
        var brandA = await _operator.RegisterBrandAsync("Synthetic brand A");
        var brandB = await _operator.RegisterBrandAsync("Synthetic brand B");
        await using var api = await ActivityApi.StartAsync(Database.App);

        await _operator.ApproveAsync("brand_onboarding", brandId: brandA);

        await api.AllowsBrandAsync(brandA);
        await api.DeniesBrandAsync(brandB, "not_approved");
        await api.DeniesAsync("brand_onboarding", "not_approved");
        await api.DeniesAsync("public_publishing", "not_approved");
    }

    [Fact]
    public async Task AWholeApprovalCoversEveryBrandThatIsNotPaused()
    {
        var brandA = await _operator.RegisterBrandAsync("Synthetic brand A");
        var brandB = await _operator.RegisterBrandAsync("Synthetic brand B");
        await using var api = await ActivityApi.StartAsync(Database.App);
        await _operator.ApproveAsync("brand_onboarding");
        await _operator.PauseAsync("brand_onboarding", brandA);

        await api.DeniesBrandAsync(brandA, "brand_paused");
        await api.AllowsBrandAsync(brandB);
        await api.AllowsAsync("brand_onboarding");
    }

    [Fact]
    public async Task AWholePauseWinsOverABrandApproval()
    {
        var brandA = await _operator.RegisterBrandAsync("Synthetic brand A");
        await using var api = await ActivityApi.StartAsync(Database.App);
        await _operator.ApproveAsync("brand_onboarding", brandId: brandA);
        await _operator.PauseAsync("brand_onboarding");

        await api.DeniesBrandAsync(brandA, "paused");
        await _operator.ApproveAsync("brand_onboarding", version: 1, brandId: brandA);
        await api.DeniesBrandAsync(brandA, "paused");
    }

    [Fact]
    public async Task RevokingTheWholeActivityAlsoRevokesItsBrands()
    {
        var brandA = await _operator.RegisterBrandAsync("Synthetic brand A");
        var brandB = await _operator.RegisterBrandAsync("Synthetic brand B");
        await using var api = await ActivityApi.StartAsync(Database.App);
        await _operator.ApproveAsync("brand_onboarding");
        await _operator.ApproveAsync("brand_onboarding", brandId: brandA);

        await _operator.RevokeAsync("brand_onboarding", version: 1);

        await api.DeniesBrandAsync(brandA, "revoked");
        await api.DeniesBrandAsync(brandB, "revoked");
        Assert.Equal(["whole", "brand"], await DatabaseFixture.QueryAsync(Database.App, """
            SELECT CASE WHEN scope_id IS NULL THEN 'whole' ELSE 'brand' END FROM audit.records
            WHERE action = 'stage.revoked' ORDER BY scope_id NULLS FIRST
            """));
    }

    [Fact]
    public async Task CaseAccessContinuesWhenEverythingElseIsPaused()
    {
        await using var api = await ActivityApi.StartAsync(Database.App);
        await _operator.ApproveAsync("complaint_access");
        await _operator.ApproveAsync("appeal_access");
        foreach (var activity in Activity.All.Where(activity => !activity.IsCaseAccess))
            await _operator.PauseAsync(activity.Code);

        await api.AllowsAsync("complaint_access");
        await api.AllowsAsync("appeal_access");
        await _operator.PauseAsync("complaint_access", alternateChannel: "Synthetic phone line");
        await api.DeniesAsync("complaint_access", "paused");
        await api.AllowsAsync("appeal_access");
    }

    [Fact]
    public async Task AnApprovalForAnotherEnvironmentOrPeriodAllowsNothing()
    {
        var brandA = await _operator.RegisterBrandAsync("Synthetic brand A");
        await _operator.ApproveAsync("visitor_events");
        await _operator.ApproveAsync("brand_onboarding", brandId: brandA);

        await using (var elsewhere = await ActivityApi.StartAsync(Database.App, environment: "other"))
        {
            await elsewhere.DeniesAsync("visitor_events", "other_environment");
            await elsewhere.DeniesBrandAsync(brandA, "other_environment");
        }

        await using var restored = await ActivityApi.StartAsync(Database.App, period: "period-2");
        await restored.DeniesAsync("visitor_events", "earlier_period");
        await restored.DeniesBrandAsync(brandA, "earlier_period");
    }

    [Fact]
    public async Task ARestoredPauseStillAppliesInANewPeriod()
    {
        await _operator.ApproveAsync("visitor_events");
        await _operator.PauseAsync("visitor_events");
        await using var api = await ActivityApi.StartAsync(Database.App, period: "period-2");
        await api.DeniesAsync("visitor_events", "paused");

        // An approval in the new period does not lift it either.
        await using var admin = new AdminApi(Database.App, _admin.Clock,
            builder => builder.UseSetting(RecoverySettings.PeriodKey, "period-2"));
        var browser = await admin.SignedInAsync(await admin.EnrolledAsync("second@example.test"));
        await browser.ApproveAsync("visitor_events", version: 2);
        await api.DeniesAsync("visitor_events", "paused");
        await browser.ReopenAsync("visitor_events", version: 3);
        await api.AllowsAsync("visitor_events");
    }

    [Theory]
    [InlineData("on", "period-1", "test", "recovery_hold")]
    [InlineData(null, "period-1", "test", "settings_invalid")]
    [InlineData("OFF", "period-1", "test", "settings_invalid")]
    [InlineData("off", null, "test", "settings_invalid")]
    [InlineData("off", "period-1", " ", "settings_invalid")]
    [InlineData("except_case_access", null, "test", "settings_invalid")]
    public async Task AHoldOrBadSettingsDenyEveryActivity(string? hold, string? period, string? environment, string reason)
    {
        foreach (var activity in Activity.All)
            await _operator.ApproveAsync(activity.Code);
        await using var api = await ActivityApi.StartAsync(Database.App, hold, period, environment);

        foreach (var activity in Activity.All)
            await api.DeniesAsync(activity.Code, reason);
    }

    [Fact]
    public async Task TheCaseAccessSettingLetsThroughOnlyApprovedCaseAccess()
    {
        await _operator.ApproveAsync("complaint_access");
        await _operator.ApproveAsync("visitor_events");
        await using var api = await ActivityApi.StartAsync(Database.App, hold: "except_case_access");

        await api.AllowsAsync("complaint_access");
        await api.DeniesAsync("appeal_access", "not_approved");
        await api.DeniesAsync("visitor_events", "recovery_hold");
    }

    [Fact]
    public async Task AFailedReadDeniesAndLogsNoConnectionDetails()
    {
        await using var api = await ActivityApi.StartAsync(
            "Host=127.0.0.1;Port=1;Database=businessdb;Username=marker-user;Password=marker-password;Timeout=2");

        await api.DeniesAsync("visitor_events", "check_failed");

        Assert.Contains("Could not check activity visitor_events", api.Logs, StringComparison.Ordinal);
        Assert.DoesNotContain("marker-", api.Logs, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ABrandIsRefusedForAnActivityWithoutBrandScope()
    {
        var brandA = await _operator.RegisterBrandAsync("Synthetic brand A");
        await using var api = await ActivityApi.StartAsync(Database.App);
        await using var scope = api.Services.CreateAsyncScope();
        var gate = scope.ServiceProvider.GetRequiredService<IActivityGate>();

        await Assert.ThrowsAsync<ArgumentException>(() => gate.CheckAsync(Activity.VisitorEvents, brandA, CancellationToken));
    }

    private sealed class StoppedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
