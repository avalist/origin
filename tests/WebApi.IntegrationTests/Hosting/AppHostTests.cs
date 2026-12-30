using System.Diagnostics;
using System.Net;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.Diagnostics.HealthChecks;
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
        await app.ResourceNotifications.WaitForResourceHealthyAsync("files", timeout.Token);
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

    /// <summary>TF-11-TC03. The CMS starts with its limited login on an empty database, after its own migration step.</summary>
    [Fact]
    public async Task CmsStartsAfterItsMigrations()
    {
        using var timeout = Timeout();
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.AppHost>(DatabaseFixture.AppHostArguments, timeout.Token);
        foreach (var other in builder.Resources.Where(resource =>
                     resource is not (PostgresServerResource or ParameterResource or ConnectionStringResource)
                     && resource.Name is not ("cms" or "cms-migrations")).ToList())
        {
            builder.Resources.Remove(other);
        }

        await using var app = await builder.BuildAsync(timeout.Token);
        await app.StartAsync(timeout.Token);

        await app.ResourceNotifications.WaitForResourceHealthyAsync("cms", timeout.Token);
        Assert.Equal(0, await MigrationExitCodeAsync(app, timeout.Token, "cms-migrations"));
    }

    /// <summary>TF-08-TC08. Looks only at the plan of what to start, so it never opens a developer's volume.</summary>
    [Theory]
    [InlineData(true, "origin-dev-postgres", "origin-dev-files")]
    [InlineData(false)]
    public async Task FilesAreKeptOrThrownAwayTogetherWithTheDatabase(bool keepData, params string[] expected)
    {
        await using var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.AppHost>(
            [$"--Postgres:KeepData={keepData}"], TestContext.Current.CancellationToken);

        var volumes = builder.Resources.SelectMany(resource => resource.Annotations.OfType<ContainerMountAnnotation>())
            .Where(mount => mount.Type == ContainerMountType.Volume).Select(mount => mount.Source);

        Assert.Equal(expected.Order(), volumes.Order());
    }

    /// <summary>TF-08-TC08. The second start finds the bucket that the first one made, as on a developer's computer.</summary>
    [Fact]
    public async Task StorageStartsAgainWithKeptFiles()
    {
        var volume = $"origin-test-files-{Guid.NewGuid():N}";
        try
        {
            for (var start = 0; start < 2; start++)
            {
                using var timeout = Timeout();
                await using var app = await StartAsync(builder =>
                {
                    foreach (var other in builder.Resources.Where(resource => resource is not ParameterResource && resource.Name != "files").ToList())
                        builder.Resources.Remove(other);
                    builder.CreateResourceBuilder(builder.Resources.OfType<ContainerResource>().Single()).WithVolume(volume, "/data");
                }, timeout.Token);

                // This also waits until the bucket can be used.
                var files = await app.ResourceNotifications.WaitForResourceHealthyAsync("files", timeout.Token);
                Assert.Equal(HealthStatus.Healthy, files.Snapshot.HealthStatus);
            }
        }
        finally
        {
            await RemoveVolumeAsync(volume);
        }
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

    private static async Task<int?> MigrationExitCodeAsync(
        DistributedApplication app, CancellationToken cancellationToken, string name = "migrations")
    {
        var migrations = await app.ResourceNotifications.WaitForResourceAsync(name,
            state => state.Snapshot.ExitCode is not null, cancellationToken);
        return migrations.Snapshot.ExitCode;
    }

    /// <summary>The containers of a stopped AppHost can take a moment to disappear, and until then the volume is in use.</summary>
    private static async Task RemoveVolumeAsync(string volume)
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            using var docker = Process.Start(new ProcessStartInfo("docker", ["volume", "rm", "--force", volume])
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true
            })!;
            await docker.WaitForExitAsync(CancellationToken.None);
            if (docker.ExitCode == 0)
                return;
            await Task.Delay(TimeSpan.FromMilliseconds(500), CancellationToken.None);
        }

        TestContext.Current.AddWarning($"The volume {volume} could not be removed.");
    }
}
