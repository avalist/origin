using Origin.WebApi.IntegrationTests.Seller;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;

namespace Origin.WebApi.IntegrationTests.Operations;

/// <summary>
/// TF-22: operators change stages in one API instance, and another instance is asked for the activity. The rules
/// themselves are tested in StageDecisionTests.
/// </summary>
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
    public async Task APauseAppliesToTheNextRequestAndReopeningRestoresTheApproval()
    {
        await using var api = await ActivityApi.StartAsync(Database.App);
        await _operator.ApproveAsync("visitor_events");
        await _operator.ApproveAsync("complaint_access");
        await api.AllowsAsync("visitor_events");

        await _operator.PauseAsync("visitor_events");
        await api.DeniesAsync("visitor_events", "paused");
        await api.AllowsAsync("complaint_access");

        await _operator.ReopenAsync("visitor_events", version: 2);
        await api.AllowsAsync("visitor_events");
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
    public async Task AFailedReadDeniesAndLogsNoConnectionDetails()
    {
        await using var api = await ActivityApi.StartAsync(
            "Host=127.0.0.1;Port=1;Database=businessdb;Username=marker-user;Password=marker-password;Timeout=2");

        await api.DeniesAsync("visitor_events", "check_failed");

        Assert.Contains("Could not check activity visitor_events", api.Logs, StringComparison.Ordinal);
        Assert.DoesNotContain("marker-", api.Logs, StringComparison.Ordinal);
    }
}
