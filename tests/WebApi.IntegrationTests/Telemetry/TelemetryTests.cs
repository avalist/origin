extern alias WebApi;

using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Telemetry;

[Collection("Database")]
public sealed class TelemetryTests(DatabaseFixture database)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private const string Email = "marker-email@probe.test";
    private const string Password = "marker-password-5d1c";
    private const string Code = "marker-code-8e42";
    private const string Token = "marker-token-b907";
    private const string Reason = "marker-reason-3a6f";
    private const string Query = "marker-query-c218";

    private static readonly TelemetryHost.Submitted Body = new(Email, Password, Code, Token, Reason);

    [Fact]
    public async Task SubmittedValuesReachNoSignal()
    {
        await database.ResetAsync();
        await PrepareDatabaseAsync();
        await using var host = await TelemetryHost.StartAsync(database.App, CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, await PostAsync(host, $"probe/sign-in?note={Query}"));
        foreach (var kind in (string[])["save", "query", "command", "json", "raise", "commit", "parse"])
        {
            var status = await PostAsync(host, $"probe/failure/{kind}?note={Query}");
            Assert.True(status == HttpStatusCode.InternalServerError, $"{kind} returned {(int)status}.");
        }

        using var badBody = new StringContent($"{{\"email\": {Email}", System.Text.Encoding.UTF8, "application/json");
        using var rejected = await host.Client.PostAsync(Path("probe/sign-in"), badBody, CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        using var unbound = await host.Client.GetAsync(Path($"probe/number?value={Query}"), CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, unbound.StatusCode);

        await host.StopAsync();

        var signals = new Dictionary<string, string>
        {
            ["traces"] = host.Sink.Received("traces"),
            ["logs"] = host.Sink.Received("logs"),
            ["metrics"] = host.Sink.Received("metrics"),
            ["console"] = host.Console
        };

        // Proof that each signal was captured, so an empty search means something.
        Assert.Contains("probe/failure", signals["traces"], StringComparison.Ordinal);
        Assert.Contains("22P02", signals["traces"], StringComparison.Ordinal);
        Assert.Contains("Unhandled exception", signals["logs"], StringComparison.Ordinal);
        Assert.Contains("origin.auth.sign_ins", signals["metrics"], StringComparison.Ordinal);
        Assert.Contains("Unhandled exception", signals["console"], StringComparison.Ordinal);

        var leaks = from signal in signals
                    from marker in (string[])[Email, Password, Code, Token, Reason, Query]
                    where signal.Value.Contains(marker, StringComparison.Ordinal)
                    select $"{marker} in {signal.Key}";
        Assert.Empty(leaks);
        Assert.DoesNotContain(host.Spans, span => span.GetTagItem("db.query.text") is not null);
    }

    [Theory]
    [InlineData("probe/sign-in", HttpStatusCode.Unauthorized, null)]
    [InlineData("probe/failure/command", HttpStatusCode.InternalServerError, "22P02")]
    public async Task OneTraceIdLinksTheWholeRequest(string path, HttpStatusCode expected, string? sqlState)
    {
        await database.ResetAsync();
        await using var host = await TelemetryHost.StartAsync(database.App, CancellationToken);

        using var response = await host.Client.PostAsJsonAsync(Path(path), Body, CancellationToken);
        Assert.Equal(expected, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        var traceId = ActivityContext.Parse(problem.GetProperty("traceId").GetString()!, null).TraceId;
        await host.StopAsync();

        var spans = host.Spans.Where(span => span.TraceId == traceId && span.Recorded).ToList();
        var request = Assert.Single(spans, span => span.Kind == ActivityKind.Server);
        var databaseSpans = spans.Where(span => span.Kind == ActivityKind.Client).ToList();
        Assert.NotEmpty(databaseSpans);
        Assert.All(databaseSpans, span => Assert.Equal(request.SpanId, span.ParentSpanId));
        Assert.Contains(host.Logs, log => log.TraceId == traceId);

        if (sqlState is null)
        {
            Assert.Equal([traceId.ToString()],
                await DatabaseFixture.QueryAsync(database.App, "SELECT trace_id FROM audit.records"));
        }
        else
        {
            var failed = Assert.Single(databaseSpans, span => span.Status == ActivityStatusCode.Error);
            Assert.Equal(sqlState, failed.GetTagItem("db.response.status_code"));
            Assert.Equal("postgresql", failed.GetTagItem("db.system.name"));
            Assert.Empty(failed.Events);
        }
    }

    [Theory]
    [InlineData(200, 19, false)] // Normal traffic.
    [InlineData(0, 20, true)]
    [InlineData(50, 60, true)]
    public async Task RepeatedSignInFailuresFireTheAlert(int successes, int failures, bool fires)
    {
        var rule = AlertRule.Load();
        await using var host = await TelemetryHost.StartAsync(database.App, CancellationToken);

        var counters = host.SecurityMetrics;
        for (var i = 0; i < successes; i++)
            counters.SignIn(SignInOutcome.Success);
        for (var i = 0; i < failures; i++)
            counters.SignIn(SignInOutcome.Failed);
        await host.StopAsync();

        Assert.Equal(failures, rule.Total(host.Metrics));
        Assert.Equal(fires, rule.Fires(host.Metrics));
    }

    [Fact]
    public async Task ApiTurnsOffTheDatabaseLogsThatCarryExceptions()
    {
        await using var factory = new WebApplicationFactory<WebApi::Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:businessdb", database.App));
        var loggers = factory.Services.GetRequiredService<ILoggerFactory>();

        foreach (var category in (string[])["Query", "Update", "Database.Command"])
            Assert.False(loggers.CreateLogger($"Microsoft.EntityFrameworkCore.{category}").IsEnabled(LogLevel.Critical));
    }

    private static Uri Path(string path) => new($"/api/v1/{path}", UriKind.Relative);

    private static async Task<HttpStatusCode> PostAsync(TelemetryHost host, string path)
    {
        using var response = await host.Client.PostAsJsonAsync(Path(path), Body, CancellationToken);
        return response.StatusCode;
    }

    private Task PrepareDatabaseAsync() => DatabaseFixture.ExecuteAsync(database.Migrator, """
        CREATE TABLE reference.probes (value text NOT NULL);
        CREATE FUNCTION reference.probe_reject() RETURNS trigger LANGUAGE plpgsql
            AS $body$ BEGIN RAISE EXCEPTION 'rejected %', NEW.value; END $body$;
        CREATE CONSTRAINT TRIGGER probe_reject AFTER INSERT ON reference.probes
            DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION reference.probe_reject();
        CREATE FUNCTION reference.probe_raise(value text) RETURNS void LANGUAGE plpgsql
            AS $body$ BEGIN RAISE EXCEPTION 'rejected %', value; END $body$;
        """);
}