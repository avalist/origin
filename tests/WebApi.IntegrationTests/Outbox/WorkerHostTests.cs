using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Trace;
using Origin.BackgroundJobs;
using Origin.BackgroundJobs.TestWorker;
using Origin.BuildingBlocks.Persistence;
using Origin.Modules.Audit;
using Origin.Modules.Identity;
using Origin.Modules.Operations;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;

namespace Origin.WebApi.IntegrationTests.Outbox;

/// <summary>TF-09, and TF-22 for background work.</summary>
public sealed class WorkerHostTests(DatabaseFixture database) : OutboxTest(database)
{
    private const string Dispatcher = "Origin.BuildingBlocks.Outbox.OutboxDispatcher";

    [Fact]
    public async Task OnlyTheWorkerRunsTheDispatcher()
    {
        await using var api = new AdminApi(Database.App);
        await using var worker = Build();

        Assert.DoesNotContain(Dispatcher, HostedServices(api.Services));
        Assert.Contains(Dispatcher, HostedServices(worker.Services));
    }

    [Fact]
    public async Task TheWorkerServesOnlyHealthAndLimitsItsConnections()
    {
        await using var worker = Build();

        Assert.Equal(["/alive", "/health"], ((IEndpointRouteBuilder)worker).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>().Select(endpoint => endpoint.RoutePattern.RawText).Order(StringComparer.Ordinal));
        Assert.Equal(10, new NpgsqlConnectionStringBuilder(
            worker.Configuration.GetRequiredConnectionString(ModuleDatabase.ConnectionName)).MaxPoolSize);
        foreach (var category in (string[])["Query", "Update", "Database.Command"])
        {
            Assert.False(worker.Services.GetRequiredService<ILoggerFactory>()
                .CreateLogger($"Microsoft.EntityFrameworkCore.{category}").IsEnabled(LogLevel.Critical));
        }
    }

    [Theory]
    [InlineData("on")]
    [InlineData("except_case_access")]
    [InlineData("OFF")]
    public async Task NoWorkStartsDuringAHoldOrWithBadSettings(string hold)
    {
        var id = await PublishAsync(JobKind.Normal);
        await using var worker = new Worker(Database.Worker, new WorkerSettings { Hold = hold });

        await UntilAsync(async () => await worker.StatusAsync("/health") == HttpStatusCode.OK, "a healthy worker");
        await Task.Delay(TimeSpan.FromSeconds(1), CancellationToken); // About 20 polls.

        Assert.Equal("waiting 0", await StateAsync(id));
        Assert.Contains("Background work is on hold", worker.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ItemsFromAnotherPeriodOrFromNoneAreQuarantined()
    {
        var restored = await PublishAsync(JobKind.Normal);
        var unlabelled = await PublishAsync(new JobRequested(Guid.CreateVersion7(), JobKind.Normal), period: null);
        var current = await PublishAsync(new JobRequested(Guid.CreateVersion7(), JobKind.Normal), period: "period-2");
        await using var worker = new Worker(Database.Worker, new WorkerSettings { Period = "period-2" });

        // The current item was published last, so the others were passed over.
        await UntilAsync($"SELECT 'done' FROM jobs.outbox_messages WHERE id = '{current}' AND processed_at IS NOT NULL");

        Assert.Equal("waiting 0", await StateAsync(restored));
        Assert.Equal("waiting 0", await StateAsync(unlabelled));
    }

    [Fact]
    public async Task AJobIsDeniedRightAfterItsActivityIsPaused()
    {
        await ExecuteAsync("""
            INSERT INTO operations.stage_states (id, activity, version, approval_environment, approval_recovery_period, approval_gates,
                approval_policy_version, approval_founder_name, approval_authorized_on, approval_evidence_reference, approval_approved_at)
            VALUES (gen_random_uuid(), 'visitor_events', 1, 'test', 'period-1', '{L1}', 'p', 'Test Founder', now(), 'e', now())
            """);
        await using var worker = new Worker(Database.Worker);
        var allowed = await PublishAsync(JobKind.NeedVisitorEvents);
        await UntilAsync(Settled);

        await ExecuteAsync("UPDATE operations.stage_states SET version = 2, pause_reason = 'Synthetic pause', pause_paused_at = now()");
        var denied = await PublishAsync(JobKind.NeedVisitorEvents);
        await UntilAsync(Settled);

        Assert.Equal("job", await EffectsAsync(allowed));
        Assert.Equal("failed 8 activity_unavailable", await StateAsync(denied));
        Assert.Equal("", await EffectsAsync(denied));
    }

    [Fact]
    public async Task StoppingFinishesRunningWorkAndTakesNoMore()
    {
        await using var worker = Build();
        await worker.StartAsync(CancellationToken);
        var running = await PublishAsync(JobKind.Normal, workMs: 1000);
        await UntilAsync("SELECT 'claimed' FROM jobs.outbox_messages WHERE lease_until IS NOT NULL");

        var stopping = worker.StopAsync(CancellationToken);
        var late = await PublishAsync(JobKind.Normal);
        await stopping;

        Assert.Equal("processed 1", await StateAsync(running));
        Assert.Equal("waiting 0", await StateAsync(late));
    }

    [Fact]
    public async Task WorkThatOutlastsTheGracePeriodReturnsWhenItsLeaseEnds()
    {
        await using (var worker = Build(new WorkerSettings { ShutdownGrace = TimeSpan.FromMilliseconds(200) }))
        {
            await worker.StartAsync(CancellationToken);
            await PublishAsync(JobKind.Hang);
            await UntilAsync("SELECT 'claimed' FROM jobs.outbox_messages WHERE lease_until IS NOT NULL");
            await worker.StopAsync(CancellationToken);
        }

        Assert.Equal("1 true ", await ScalarAsync(
            "SELECT attempts || ' ' || (lease_until IS NOT NULL)::text || ' ' || coalesce(error_code, '') FROM jobs.outbox_messages"));
    }

    [Fact]
    public async Task OneTraceLinksThePublisherToTheWorkAndHoldsNoMessages()
    {
        List<Activity> spans = [];
        List<LogRecord> logs = [];
        await using var worker = Build(configure: builder =>
        {
            builder.Services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddInMemoryExporter(spans));
            builder.Services.Configure<OpenTelemetryLoggerOptions>(options => options.AddInMemoryExporter(logs));
        });
        await worker.StartAsync(CancellationToken);
        var started = DateTime.UtcNow;
        ActivityTraceId traceId;
        using (var request = new Activity("request").SetIdFormat(ActivityIdFormat.W3C))
        {
            request.ActivityTraceFlags = ActivityTraceFlags.Recorded;
            request.Start();
            traceId = request.TraceId;
            await PublishAsync(JobKind.Normal);
            await PublishAsync(JobKind.FailInDatabase);
        }

        // The exporter also sees this test's own queries, unless they belong to a trace that is not sampled.
        using (new Activity("test queries").Start())
            await UntilAsync(Settled);
        await worker.StopAsync(CancellationToken);

        var work = spans.Where(span => span.Source.Name == "Origin.Outbox").ToList();
        Assert.Equal(9, work.Count);
        Assert.All(work, span => Assert.Equal(traceId, span.TraceId));
        Assert.Contains(spans, span => span.Kind == ActivityKind.Client && span.TraceId == traceId && work.Exists(item => item.SpanId == span.ParentSpanId));
        // Polling the database leaves no spans. Loading the data protection keys does, once, while the host starts.
        Assert.All(spans.Where(span => span.StartTimeUtc > started), span => Assert.Equal(traceId, span.TraceId));
        Assert.Contains(logs, log => log.TraceId == traceId);
        Assert.DoesNotContain(logs, log => $"{log.FormattedMessage} {log.Exception}".Contains("marker-secret", StringComparison.Ordinal));
        Assert.DoesNotContain(spans.Where(span => span.Recorded), span =>
            $"{span.StatusDescription} {string.Join(' ', span.TagObjects)} {string.Join(' ', span.Events.SelectMany(item => item.Tags))}"
                .Contains("marker-secret", StringComparison.Ordinal));
    }

    private WebApplication Build(WorkerSettings? settings = null, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WorkerHost.CreateBuilder((settings ?? new WorkerSettings()).Arguments(Database.Worker),
            [new IdentityModule(), new AuditModule(), new OperationsModule(), new JobsModule()]);
        configure?.Invoke(builder);
        return builder.BuildWorker();
    }

    private static IEnumerable<string?> HostedServices(IServiceProvider services) =>
        services.GetServices<IHostedService>().Select(service => service.GetType().FullName);
}
