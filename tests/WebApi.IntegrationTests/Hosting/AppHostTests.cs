using System.Net;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;
using Aspire.Hosting.Testing;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Hosting;

/// <summary>Runs AppHost without the web apps: PostgreSQL, then MigrationService, then the API.</summary>
[Trait("Category", "Smoke")]
public sealed class AppHostTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(2);

    [Fact]
    public async Task ApiStartsAfterMigrationsSucceed()
    {
        using var timeout = Timeout();
        await using var app = await StartAsync(_ => { }, timeout.Token);

        await app.ResourceNotifications.WaitForResourceHealthyAsync("api", timeout.Token);
        await app.ResourceNotifications.WaitForResourceHealthyAsync("background-jobs", timeout.Token);
        foreach (var host in (string[])["api", "background-jobs"])
        {
            using var client = app.CreateHttpClient(host, "http");
            using var response = await client.GetAsync(new Uri("/health", UriKind.Relative), timeout.Token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        Assert.Equal(0, await MigrationExitCodeAsync(app, timeout.Token));
    }

    [Fact]
    public async Task FailedMigrationStopsTheApiFromStarting()
    {
        using var timeout = Timeout();
        await using var app = await StartAsync(builder =>
        {
            // The API role cannot create a schema, so the migration fails.
            var restricted = builder.Resources.OfType<ConnectionStringResource>().Single(resource => resource.Name == "businessdb");
            var migrations = builder.Resources.OfType<IResourceWithEnvironment>().Single(resource => resource.Name == "migrations");
            builder.CreateResourceBuilder(migrations)
                .WithEnvironment("ConnectionStrings__businessdb-migrations", restricted.ConnectionStringExpression);
        }, timeout.Token);

        var api = await app.ResourceNotifications.WaitForResourceAsync("api",
            state => KnownResourceStates.TerminalStates.Contains(state.Snapshot.State?.Text)
                || state.Snapshot.State?.Text == KnownResourceStates.Running, timeout.Token);

        Assert.Equal(KnownResourceStates.FailedToStart, api.Snapshot.State?.Text);
        Assert.Equal(1, await MigrationExitCodeAsync(app, timeout.Token));
    }

    private static CancellationTokenSource Timeout()
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        source.CancelAfter(Limit);
        return source;
    }

    private static async Task<DistributedApplication> StartAsync(
        Action<IDistributedApplicationTestingBuilder> configure, CancellationToken cancellationToken)
    {
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.AppHost>(DatabaseFixture.AppHostArguments, cancellationToken);
        // The web apps need npm packages and fixed ports. The browser smoke tests cover them.
        foreach (var webApp in builder.Resources.OfType<JavaScriptAppResource>().ToList())
            builder.Resources.Remove(webApp);

        // Tests run without the dashboard, so each process would wait for a telemetry export that cannot succeed.
        foreach (var project in builder.Resources.OfType<IResourceWithEnvironment>().Where(resource => resource.Name is "migrations" or "api" or "background-jobs").ToList())
            builder.CreateResourceBuilder(project).WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", "");

        configure(builder);
        var app = await builder.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);
        return app;
    }

    private static async Task<int?> MigrationExitCodeAsync(DistributedApplication app, CancellationToken cancellationToken)
    {
        var migrations = await app.ResourceNotifications.WaitForResourceAsync("migrations",
            state => state.Snapshot.ExitCode is not null, cancellationToken);
        return migrations.Snapshot.ExitCode;
    }
}
