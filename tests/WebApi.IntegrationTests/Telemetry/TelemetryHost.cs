using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Security;
using Origin.ServiceDefaults;
using Origin.WebApi.IntegrationTests.ReferenceModule.Domain;

namespace Origin.WebApi.IntegrationTests.Telemetry;

/// <summary>
/// A host with the API's real telemetry, error handling and log filters, plus probe endpoints that stand in for
/// sign-in and force failures. Read the captured signals only after <see cref="StopAsync"/>, which flushes them.
/// </summary>
internal sealed partial class TelemetryHost : IAsyncDisposable
{
    public const string AccountId = "probe-account";

    private readonly WebApplication _app;
    private readonly TextWriter _previousConsole;
    private readonly StringWriter _console;
    private readonly OpenRequestSpans _openRequests = new();
    private bool _stopped;

    private TelemetryHost(WebApplication app, TextWriter previousConsole, StringWriter console)
    {
        _app = app;
        _previousConsole = previousConsole;
        _console = console;
    }

    public HttpClient Client { get; private set; } = null!;

    public OtlpSink Sink { get; private init; } = null!;

    public List<Activity> Spans { get; private init; } = [];

    public List<LogRecord> Logs { get; private init; } = [];

    public List<MetricSnapshot> Metrics { get; private init; } = [];

    public string Console => _console.ToString();

    public static async Task<TelemetryHost> StartAsync(string connectionString, CancellationToken cancellationToken)
    {
        var sink = new OtlpSink();
        var previousConsole = System.Console.Out;
        var console = new StringWriter();
        System.Console.SetOut(TextWriter.Synchronized(console));

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(
        [
            new("ConnectionStrings:businessdb", connectionString),
            new("OTEL_EXPORTER_OTLP_ENDPOINT", sink.Endpoint),
            new("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
        ]);
        builder.AddServiceDefaults();
        builder.Logging.HideDatabaseErrorMessages();
        builder.Services.AddApiConventions();
        builder.Services.AddModuleDbContext<ProbeContext>(builder.Configuration, "reference");

        List<Activity> spans = [];
        List<LogRecord> logs = [];
        List<MetricSnapshot> metrics = [];
        builder.Services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddInMemoryExporter(spans));
        builder.Services.ConfigureOpenTelemetryMeterProvider(meters => meters.AddInMemoryExporter(
            metrics, reader => reader.TemporalityPreference = MetricReaderTemporalityPreference.Delta));
        builder.Services.Configure<OpenTelemetryLoggerOptions>(options => options.AddInMemoryExporter(logs));

        var app = builder.Build();
        var host = new TelemetryHost(app, previousConsole, console)
        {
            Sink = sink,
            Spans = spans,
            Logs = logs,
            Metrics = metrics
        };
        // Added after the in-memory exporter, so a span counts as ended only once it is in the list.
        app.Services.GetRequiredService<TracerProvider>().AddProcessor(host._openRequests);
        app.Use((context, next) =>
        {
            host._openRequests.Add(Activity.Current!);
            return next(context);
        });
        app.UseApiProblems();
        MapProbes(app.MapApi());

        await app.StartAsync(cancellationToken);
        host.Client = app.GetTestClient();
        return host;
    }

    /// <summary>Stops the host, which flushes every exporter and the console logger.</summary>
    public async Task StopAsync()
    {
        if (_stopped)
            return;

        _stopped = true;
        Client.Dispose();
        await _openRequests.WaitUntilEndedAsync();
        await _app.StopAsync();
        await _app.DisposeAsync();
        System.Console.SetOut(_previousConsole);
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        Sink.Dispose();
    }

    /// <summary>
    /// The test server completes a response before the host ends that request's span, and stopping the host does
    /// not wait for it. Without this wait the server span is sometimes missing from the captured signals.
    /// </summary>
    private sealed class OpenRequestSpans : BaseProcessor<Activity>
    {
        private readonly ConcurrentDictionary<Activity, bool> _open = new();

        public void Add(Activity request) => _open.TryAdd(request, true);

        public override void OnEnd(Activity data) => _open.TryRemove(data, out _);

        public async Task WaitUntilEndedAsync()
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (!_open.IsEmpty)
                await Task.Delay(TimeSpan.FromMilliseconds(10), limit.Token);
        }
    }

    private static void MapProbes(IEndpointRouteBuilder api)
    {
        api.MapPost("/probe/sign-in", async (
            Submitted body, ProbeContext context, SecurityMetrics metrics, ILogger<ProbeContext> logger) =>
        {
            context.AppendAudit(
                new AuditEntry(AuditActions.OperatorSignInFailed, new AuditActor("operator", AccountId),
                    new AuditTarget("operator", AccountId), AuditOutcome.Failed)
                { Reason = "bad_password" },
                TimeProvider.System);
            await context.SaveChangesAsync();
            metrics.SignIn(SignInOutcome.Failed);
            LogSignInFailed(logger, "bad_password");
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        });

        api.MapPost("/probe/sign-in-success", (SecurityMetrics metrics) =>
        {
            metrics.SignIn(SignInOutcome.Success);
            return Results.Ok();
        });

        api.MapGet("/probe/number", (int value) => Results.Ok(value));

        // Each failure makes the database or a parser see a submitted value.
        api.MapPost("/probe/failure/{kind}", async (string kind, Submitted body, ProbeContext context) =>
        {
            var database = context.Database;
            switch (kind)
            {
                case "save":
                    context.Add(new Item(body.Email, 1));
                    context.Add(new Item(body.Email, 1));
                    await context.SaveChangesAsync();
                    break;
                case "query":
                    await database.SqlQuery<int>($"SELECT {body.Email}::int AS \"Value\"").ToListAsync();
                    break;
                case "command":
                    await database.ExecuteSqlAsync($"SELECT {body.Password}::int");
                    break;
                case "json":
                    await database.ExecuteSqlAsync($"SELECT {body.Token}::jsonb");
                    break;
                case "raise":
                    await database.ExecuteSqlAsync($"SELECT reference.probe_raise({body.Reason})");
                    break;
                case "commit":
                    // The deferred constraint fails at COMMIT. The function puts the value into the message.
                    await using (var transaction = await database.BeginTransactionAsync())
                    {
                        await database.ExecuteSqlAsync($"INSERT INTO reference.probes VALUES ({body.Code})");
                        await transaction.CommitAsync();
                    }

                    break;
                case "parse":
                    _ = int.Parse(body.Code, System.Globalization.CultureInfo.InvariantCulture);
                    break;
                default:
                    return Results.NotFound();
            }

            return Results.Ok();
        });
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Sign-in failed ({ReasonCode}).")]
    private static partial void LogSignInFailed(ILogger logger, string reasonCode);

    internal sealed record Submitted(string Email, string Password, string Code, string Token, string Reason);

    internal sealed class ProbeContext(DbContextOptions<ProbeContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("reference").MapAuditAppend();
            modelBuilder.Entity<Item>(item =>
            {
                item.ToTable("items");
                item.Property<uint>("Version").IsRowVersion();
            });
        }
    }
}