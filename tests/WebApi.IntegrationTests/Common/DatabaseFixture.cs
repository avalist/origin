using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Npgsql;
using Origin.BackgroundJobs.TestWorker;
using Origin.BuildingBlocks.Modules;
using Origin.Modules.Audit;
using Origin.Modules.Identity;
using Origin.Modules.Notification;
using Origin.Modules.Operations;
using Origin.Modules.Seller;
using Origin.WebApi.IntegrationTests.ReferenceModule;

[assembly: AssemblyFixture(typeof(Origin.WebApi.IntegrationTests.Common.DatabaseFixture))]

namespace Origin.WebApi.IntegrationTests.Common;

/// <summary>
/// Starts only PostgreSQL and Mailpit from the real AppHost, so tests use the same images, roles and init script.
/// Migrations run once, into a template that each test's database is copied from.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    /// <summary>The database of the init script. It stays empty.</summary>
    private const string Empty = "businessdb";

    private const string Migrated = "businessdb_migrated";

    private DistributedApplication _app = null!;
    private int _databases;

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
        new SellerModule(), new ReferenceTestModule(), new JobsModule()];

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

        await CopyAsync(Empty, Migrated);
        // PostgreSQL copies only a database that nobody is connected to, so no connection may stay in a pool.
        var migrator = new NpgsqlConnectionStringBuilder(TestDatabase.Use(Migrator, Migrated)) { Pooling = false }.ConnectionString;
        foreach (var module in Modules)
            await module.MigrateAsync(migrator, timeout.Token);
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>A new database for one test, with every migration applied or with none.</summary>
    public async Task<TestDatabase> CreateDatabaseAsync(bool migrated = true)
    {
        var name = $"test_{Interlocked.Increment(ref _databases)}";
        await CopyAsync(migrated ? Migrated : Empty, name);
        return new TestDatabase(this, name);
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

    /// <summary>A copy does not include the rights on the database itself, so those of the init script are given again.</summary>
    private async Task CopyAsync(string source, string name)
    {
        await ExecuteAsync(Superuser, $"CREATE DATABASE {name} TEMPLATE {source}");
        var grants = await QueryAsync(Superuser, $"""
            SELECT format('GRANT %s ON DATABASE {name} TO %s', privilege_type,
                CASE grantee WHEN 0 THEN 'PUBLIC' ELSE grantee::regrole::text END)
            FROM pg_database, aclexplode(datacl) WHERE datname = '{Empty}'
            """);
        await ExecuteAsync(Superuser, string.Join("; ", grants.Prepend($"REVOKE ALL ON DATABASE {name} FROM PUBLIC")));
    }

    private async Task<string> ConnectionStringAsync(string name, CancellationToken cancellationToken) =>
        await _app.GetConnectionStringAsync(name, cancellationToken)
            ?? throw new InvalidOperationException($"AppHost has no connection string '{name}'.");
}
