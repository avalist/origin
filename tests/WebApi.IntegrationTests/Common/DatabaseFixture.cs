using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Npgsql;
using Origin.BuildingBlocks.Modules;
using Origin.Modules.Audit;
using Origin.Modules.Identity;
using Origin.Modules.Notification;
using Origin.Modules.Operations;
using Origin.Modules.Seller;
using Origin.WebApi.IntegrationTests.ReferenceModule;

[assembly: AssemblyFixture(typeof(Origin.WebApi.IntegrationTests.Common.DatabaseFixture))]

namespace Origin.WebApi.IntegrationTests.Common;

/// <summary>Starts only PostgreSQL and Mailpit from the real AppHost, so tests use the same images, roles and init script.</summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private DistributedApplication _app = null!;

    public string App { get; private set; } = null!;

    /// <summary>The login of the background worker.</summary>
    public string Worker { get; private set; } = null!;

    /// <summary>The superuser, for tests that take the database away from a role.</summary>
    public string Superuser { get; private set; } = null!;

    public string Migrator { get; private set; } = null!;

    public string Cms { get; private set; } = null!;

    /// <summary>The mail server, for sending.</summary>
    public Uri Smtp { get; private set; } = null!;

    /// <summary>The web page and API of the mail server, for reading what arrived.</summary>
    public Uri Mailpit { get; private set; } = null!;

    internal static IReadOnlyList<IModule> Modules { get; } = [new IdentityModule(), new AuditModule(), new OperationsModule(), new NotificationModule(),
        new SellerModule(), new ReferenceTestModule()];

    /// <summary>For every test that starts AppHost. The launch profile would otherwise open the developer's own database.</summary>
    internal static string[] AppHostArguments { get; } = ["--Postgres:KeepData=false"];

    public async ValueTask InitializeAsync()
    {
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.AppHost>(AppHostArguments);
        foreach (var resource in builder.Resources.Where(resource =>
                     resource is not (PostgresServerResource or ParameterResource or ConnectionStringResource)
                     && resource.Name != "mailpit").ToList())
        {
            builder.Resources.Remove(resource);
        }

        _app = await builder.BuildAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await _app.StartAsync(timeout.Token);
        await _app.ResourceNotifications.WaitForResourceHealthyAsync("postgres", timeout.Token);
        await _app.ResourceNotifications.WaitForResourceHealthyAsync("mailpit", timeout.Token);
        Smtp = _app.GetEndpoint("mailpit", "smtp");
        Mailpit = _app.GetEndpoint("mailpit", "http");

        App = await ConnectionStringAsync("businessdb", timeout.Token);
        Migrator = await ConnectionStringAsync("businessdb-migrations", timeout.Token);
        Worker = await ConnectionStringAsync("businessdb-worker", timeout.Token);
        Superuser = await ConnectionStringAsync("postgres", timeout.Token);
        Cms = await ConnectionStringAsync("cmsdb", timeout.Token);
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>Removes every module schema. The migration role can do this because it owns them.</summary>
    public Task DropSchemasAsync() =>
        ExecuteAsync(Migrator, "DROP SCHEMA IF EXISTS identity, audit, operations, notification, seller, reference, jobs CASCADE");

    public async Task ResetAsync()
    {
        await DropSchemasAsync();
        foreach (var module in Modules)
            await module.MigrateAsync(Migrator, TestContext.Current.CancellationToken);
    }

    public static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    public static async Task<IReadOnlyList<string>> QueryAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var rows = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
            rows.Add(reader.GetString(0));

        return rows;
    }

    private async Task<string> ConnectionStringAsync(string name, CancellationToken cancellationToken) =>
        await _app.GetConnectionStringAsync(name, cancellationToken)
            ?? throw new InvalidOperationException($"AppHost has no connection string '{name}'.");
}
