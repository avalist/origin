using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Operations;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;

namespace Origin.WebApi.IntegrationTests.Operations;

/// <summary>Synthetic changes, sent as the portal sends them.</summary>
internal static class Stages
{
    public const string Reason = "Ticket 7: synthetic change";

    public static string Path(string activity, string change) => $"stage-controls/{activity}/{change}";

    /// <summary>Yesterday, so that the test does not depend on the hour it runs at.</summary>
    public static DateOnly AuthorizedOn => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

    public static object Approval(int version = 0, Guid? brandId = null, DateOnly? endsOn = null) => new
    {
        brandId, version, gates = (string[])["L2", "L1"], policyVersion = "policy-1", founderName = "Test Founder",
        authorizedOn = AuthorizedOn, evidenceReference = "evidence-1", endsOn
    };

    public static object Reopening(int version, Guid? brandId = null) => new
    {
        brandId, version, reason = Reason, founderName = "Test Founder", authorizedOn = AuthorizedOn,
        evidenceReference = "evidence-2"
    };

    public static object Pausing(Guid? brandId = null, string? alternateChannel = null) =>
        new { brandId, reason = Reason, alternateChannel };

    public static object Revoking(int version, Guid? brandId = null) => new { brandId, version, reason = Reason };

    public static Task ApproveAsync(this AdminBrowser browser, string activity, int version = 0, Guid? brandId = null, DateOnly? endsOn = null) =>
        browser.ExpectAsync(HttpStatusCode.NoContent, Path(activity, "approve"), Approval(version, brandId, endsOn));

    public static Task PauseAsync(this AdminBrowser browser, string activity, Guid? brandId = null, string? alternateChannel = null) =>
        browser.ExpectAsync(HttpStatusCode.NoContent, Path(activity, "pause"), Pausing(brandId, alternateChannel));

    public static Task ReopenAsync(this AdminBrowser browser, string activity, int version, Guid? brandId = null) =>
        browser.ExpectAsync(HttpStatusCode.NoContent, Path(activity, "reopen"), Reopening(version, brandId));

    public static Task RevokeAsync(this AdminBrowser browser, string activity, int version, Guid? brandId = null) =>
        browser.ExpectAsync(HttpStatusCode.NoContent, Path(activity, "revoke"), Revoking(version, brandId));

    public static async Task<JsonElement> ControlAsync(this AdminBrowser browser, string activity) =>
        (await browser.GetAsync("stage-controls")).GetProperty("activities").EnumerateArray()
            .Single(item => item.GetProperty("activity").GetString() == activity);

    public static string? Text(this JsonElement item, string name) => item.GetProperty(name).GetString();
}

/// <summary>
/// A second API instance whose endpoints need activities. It has its own clock and recovery settings, and it counts
/// the reasons for each denial.
/// </summary>
internal sealed class ActivityApi : IAsyncDisposable
{
    private readonly ApiTestHost _host;
    private readonly MeterListener _listener = new();
    private readonly ConcurrentQueue<string> _denials = new();

    private ActivityApi(ApiTestHost host)
    {
        _host = host;
        var factory = host.Services.GetRequiredService<IMeterFactory>();
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Name == "origin.stages.denials" && ReferenceEquals(instrument.Meter.Scope, factory))
                listener.EnableMeasurementEvents(instrument);
        };
        _listener.SetMeasurementEventCallback<long>((_, _, labels, _) =>
            _denials.Enqueue(string.Join(' ', labels.ToArray().Select(label => $"{label.Key}={label.Value}"))));
        _listener.Start();
    }

    public IServiceProvider Services => _host.Services;

    public string Logs => string.Join('\n', _host.Logs.Select(entry => $"{entry.Message} {entry.Exception}"));

    public static async Task<ActivityApi> StartAsync(
        string connectionString, string? hold = "off", string? period = "period-1", string? environment = "test",
        TimeProvider? clock = null) =>
        new(await ApiTestHost.StartAsync(connectionString, "Production", TestContext.Current.CancellationToken, builder =>
        {
            builder.Configuration.AddInMemoryCollection(
            [
                new(RecoverySettings.HoldKey, hold), new(RecoverySettings.PeriodKey, period),
                new(RecoverySettings.EnvironmentKey, environment)
            ]);
            builder.Services.AddSingleton(clock ?? TimeProvider.System);
            new OperationsModule().Register(builder);
        }));

    public Task AllowsAsync(string activity) => ExpectAsync($"activities/{activity}", null);

    public Task DeniesAsync(string activity, string reason) =>
        ExpectAsync($"activities/{activity}", $"activity={activity} reason={reason}");

    public Task AllowsBrandAsync(Guid brandId) => ExpectAsync($"brands/{brandId}/onboarding", null);

    public Task DeniesBrandAsync(Guid brandId, string reason) =>
        ExpectAsync($"brands/{brandId}/onboarding", $"activity=brand_onboarding reason={reason}");

    public async ValueTask DisposeAsync()
    {
        _listener.Dispose();
        await _host.DisposeAsync();
    }

    private async Task ExpectAsync(string path, string? denial)
    {
        _denials.Clear();
        using var response = await _host.Client.GetAsync(
            new Uri($"/api/v1/reference/{path}", UriKind.Relative), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        if (denial is null)
        {
            Assert.True(response.StatusCode == HttpStatusCode.NoContent, $"{path}: {body} {string.Join(',', _denials)}");
            Assert.Empty(_denials);
            return;
        }

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal([denial], _denials);
        // Every denial looks the same to the caller, whatever its reason.
        var problem = JsonElement.Parse(body);
        Assert.Equal(["type", "title", "status", "code", "traceId"], problem.EnumerateObject().Select(field => field.Name));
        Assert.Equal("activity_unavailable", problem.Text("code"));
        Assert.Equal("This is not available right now", problem.Text("title"));
    }
}
