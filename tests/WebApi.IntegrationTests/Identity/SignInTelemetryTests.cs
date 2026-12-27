using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Telemetry;

namespace Origin.WebApi.IntegrationTests.Identity;

public sealed class SignInTelemetryTests(DatabaseFixture database) : DatabaseTest(database)
{
    [Fact]
    public async Task TheRealSignInEndpointsExportNoSubmittedOrSecretValue()
    {
        using var sink = new OtlpSink();
        List<string> secrets = [];
        await using (var api = new AdminApi(Database.App, configure: builder => builder
                         .UseSetting("OTEL_EXPORTER_OTLP_ENDPOINT", sink.Endpoint)
                         .UseSetting("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")))
        {
            var user = await api.EnrolledAsync("marker-operator@example.test");
            var browser = await api.SignedInAsync(user);
            await browser.GetAsync("audit-records?actorId=marker-query-8a1f");
            await api.Browser().ExpectAsync(HttpStatusCode.Unauthorized, "auth/sign-in",
                new { email = "marker-unknown@example.test", password = "marker-password-5d1c" });
            var half = await api.PasswordDoneAsync(user);
            await half.ExpectAsync(HttpStatusCode.BadRequest, "auth/verify-code", new { code = "mark-code-77" });
            await half.ExpectAsync(HttpStatusCode.BadRequest, "auth/recovery-code", new { code = "marker-recovery-31b9" });
            using var forged = await half.PostAsync("auth/verify-code", new { code = "1" }, "marker-csrf-token-902", AdminApi.Origin);
            secrets.AddRange([user.Email, user.Password, user.Secret, user.RecoveryCodes[0], browser.Token!]);

            // A database failure in the middle of a sign-in step.
            await DatabaseFixture.ExecuteAsync(Database.Migrator, "REVOKE INSERT ON audit.records FROM business_app");
            await half.ExpectAsync(HttpStatusCode.InternalServerError, "auth/verify-code", new { code = "mark-code-78" });

            // The test server's shutdown does not wait for the exporters, so they are flushed here.
            Assert.True(api.Services.GetRequiredService<TracerProvider>().ForceFlush());
            Assert.True(api.Services.GetRequiredService<MeterProvider>().ForceFlush());
            Assert.True(api.Services.GetRequiredService<LoggerProvider>().ForceFlush());
        }

        var exported = sink.Received("traces") + sink.Received("logs") + sink.Received("metrics");

        Assert.Contains("origin.auth.sign_ins", sink.Received("metrics"), StringComparison.Ordinal);
        Assert.Contains("origin.auth.csrf_rejected", sink.Received("metrics"), StringComparison.Ordinal);
        Assert.Contains("verify-code", sink.Received("traces"), StringComparison.Ordinal);
        Assert.Contains("Unhandled exception", sink.Received("logs"), StringComparison.Ordinal);
        foreach (var value in secrets.Concat(
                 [
                     "marker-query-8a1f", "marker-unknown", "marker-password-5d1c", "mark-code-77", "mark-code-78",
                     "marker-recovery-31b9", "marker-csrf-token-902"
                 ]))
        {
            Assert.DoesNotContain(value, exported, StringComparison.OrdinalIgnoreCase);
        }
    }
}
