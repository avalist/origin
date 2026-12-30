using System.Collections.Concurrent;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Npgsql;
using Origin.BackgroundJobs.TestWorker;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Persistence;
using Origin.Modules.Audit;
using Origin.Modules.Catalogue;
using Origin.Modules.Content;
using Origin.Modules.Identity;
using Origin.Modules.Notification;
using Origin.Modules.Operations;
using Origin.Modules.Seller;
using Origin.WebApi.IntegrationTests.ReferenceModule;
using Respawn;
using Respawn.Graph;

[assembly: AssemblyFixture(typeof(Origin.WebApi.IntegrationTests.Common.DatabaseFixture))]

namespace Origin.WebApi.IntegrationTests.Common;

/// <summary>
/// Starts only PostgreSQL, Mailpit and the file storage from the real AppHost, so tests use the same images, roles and init script.
/// Migrations run once. Tests that run at the same time use different copies, which Respawn empties for the next test.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    /// <summary>The database of the init script. It stays empty.</summary>
    private const string Empty = "businessdb";

    private const string Migrated = "businessdb_migrated";

    /// <summary>Migrated databases without test data that no test is using.</summary>
    private readonly ConcurrentBag<TestDatabase> _ready = [];

    private DistributedApplication _app = null!;
    private Respawner _respawner = null!;
    private int _databases;
    private readonly Lazy<Task> _cmsMigrations;
    private readonly Lazy<Task<CmsProcess>> _cms;

    public DatabaseFixture()
    {
        _cmsMigrations = new(() => CmsProcess.MigrateAsync(CmsMigrator));
        _cms = new(() => StartCmsAsync());
    }

    public string App { get; private set; } = null!;

    /// <summary>The login of the background worker.</summary>
    public string Worker { get; private set; } = null!;

    /// <summary>The superuser, for tests that take the database away from a role.</summary>
    public string Superuser { get; private set; } = null!;

    public string Migrator { get; private set; } = null!;

    public string Cms { get; private set; } = null!;

    /// <summary>The login that changes the schema of the CMS database.</summary>
    public string CmsMigrator { get; private set; } = null!;

    /// <summary>The mail server, for sending.</summary>
    public Uri Smtp { get; private set; } = null!;

    /// <summary>The web page and API of the mail server, for reading what arrived.</summary>
    public Uri Mailpit { get; private set; } = null!;

    /// <summary>
    /// The settings that let a host use the file storage. All tests share its one bucket, so a test uses keys of its own.
    /// </summary>
    internal IReadOnlyDictionary<string, string?> FileSettings { get; private set; } = null!;

    internal static IReadOnlyList<IModule> Modules { get; } = [new IdentityModule(), new AuditModule(), new OperationsModule(), new NotificationModule(),
        new SellerModule(), new CatalogueModule(), new ContentModule(), new ReferenceTestModule(), new JobsModule()];

    /// <summary>For every test that starts AppHost. The launch profile would otherwise open the developer's own data.</summary>
    internal static string[] AppHostArguments { get; } = ["--Postgres:KeepData=false"];

    public async ValueTask InitializeAsync()
    {
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.AppHost>(AppHostArguments);
        foreach (var resource in builder.Resources.Where(resource =>
                     resource is not (PostgresServerResource or ParameterResource or ConnectionStringResource)
                     && resource.Name is not ("mailpit" or "files")).ToList())
        {
            builder.Resources.Remove(resource);
        }

        var imageSecret = builder.Resources.OfType<ParameterResource>().Single(resource => resource.Name == "files-images-secret");
        var storefrontImageSecret = builder.Resources.OfType<ParameterResource>().Single(resource => resource.Name == "files-storefront-images-secret");
        var filesSecret = builder.Resources.OfType<ParameterResource>().Single(resource => resource.Name == "files-evidence-secret");
        _app = await builder.BuildAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await _app.StartAsync(timeout.Token);
        await _app.ResourceNotifications.WaitForResourceHealthyAsync("postgres", timeout.Token);
        await _app.ResourceNotifications.WaitForResourceHealthyAsync("mailpit", timeout.Token);
        // This also waits until the bucket can be used.
        await _app.ResourceNotifications.WaitForResourceHealthyAsync("files", timeout.Token);
        Smtp = _app.GetEndpoint("mailpit", "smtp");
        Mailpit = _app.GetEndpoint("mailpit", "http");
        FileSettings = new Dictionary<string, string?>
        {
            ["ProductImages:Endpoint"] = _app.GetEndpoint("files", "http").ToString(),
            ["ProductImages:Bucket"] = "product-images",
            ["ProductImages:AccessKey"] = "origin-images",
            ["ProductImages:SecretKey"] = await imageSecret.GetValueAsync(timeout.Token),
            ["StorefrontImages:Endpoint"] = _app.GetEndpoint("files", "http").ToString(),
            ["StorefrontImages:Bucket"] = "storefront-images",
            ["StorefrontImages:AccessKey"] = "origin-storefront-images",
            ["StorefrontImages:SecretKey"] = await storefrontImageSecret.GetValueAsync(timeout.Token),
            ["Files:Endpoint"] = _app.GetEndpoint("files", "http").ToString(),
            ["Files:EvidenceBucket"] = "evidence",
            ["Files:AccessKey"] = "origin-evidence",
            ["Files:SecretKey"] = await filesSecret.GetValueAsync(timeout.Token)
        };

        App = await ConnectionStringAsync("businessdb", timeout.Token);
        Migrator = await ConnectionStringAsync("businessdb-migrations", timeout.Token);
        Worker = await ConnectionStringAsync("businessdb-worker", timeout.Token);
        Superuser = await ConnectionStringAsync("postgres", timeout.Token);
        Cms = await ConnectionStringAsync("cmsdb", timeout.Token);
        CmsMigrator = await ConnectionStringAsync("cmsdb-migrations", timeout.Token);

        await CopyAsync(Empty, Migrated);
        // PostgreSQL copies only a database that nobody is connected to, so no connection may stay in a pool.
        var migrator = new NpgsqlConnectionStringBuilder(TestDatabase.Use(Migrator, Migrated)) { Pooling = false }.ConnectionString;
        foreach (var module in Modules)
            await module.MigrateAsync(migrator, timeout.Token);

        await using var connection = new NpgsqlConnection(migrator);
        await connection.OpenAsync(timeout.Token);
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            // Migrations fill these.
            TablesToIgnore = [new Table(ModuleDatabase.MigrationsHistoryTable), new Table("identity", "roles"),
                new Table("catalogue", "terms"), new Table("catalogue", "term_history")]
        });
    }

    public async ValueTask DisposeAsync()
    {
        if (_cms.IsValueCreated && _cms.Value.IsCompletedSuccessfully)
            await (await _cms.Value).DisposeAsync();
        await _app.DisposeAsync();
    }

    /// <summary>The CMS that tests share. It starts when the first test asks for it, so a test uses brand IDs of its own.</summary>
    internal Task<CmsProcess> GetCmsAsync() => _cms.Value;

    /// <summary>A CMS for one test that stops it or changes its settings. It uses the same database.</summary>
    internal async Task<CmsProcess> StartCmsAsync(params (string Name, string? Value)[] settings)
    {
        await _cmsMigrations.Value;
        return await CmsProcess.StartAsync(Cms, settings);
    }

    /// <summary>A migrated database without test data. Give it back with <see cref="ReturnAsync"/>.</summary>
    internal async Task<TestDatabase> RentAsync() => _ready.TryTake(out var database) ? database : await CreateAsync(Migrated);

    /// <summary>Removes the rows of the test. Respawn does not undo a change to the schema or to permissions.</summary>
    internal async Task ReturnAsync(TestDatabase database)
    {
        // A killed worker's last statement could otherwise still write, and idle worker connections count towards their limit.
        NpgsqlConnection.ClearAllPools();
        await ExecuteAsync(Superuser, $"SELECT pg_terminate_backend(pid, 5000) FROM pg_stat_activity WHERE datname = '{database.Name}'");

        await using (var connection = new NpgsqlConnection(database.Migrator))
        {
            await connection.OpenAsync(CancellationToken.None);
            await _respawner.ResetAsync(connection);
        }

        _ready.Add(database);
    }

    /// <summary>A database without any migration, for one test. Disposing it drops the database.</summary>
    public Task<TestDatabase> CreateEmptyAsync() => CreateAsync(Empty);

    /// <summary>A fresh copy for tests that change migration seed data. Dispose it after use.</summary>
    internal Task<TestDatabase> CreateMigratedAsync() => CreateAsync(Migrated);

    private async Task<TestDatabase> CreateAsync(string source)
    {
        var name = $"test_{Interlocked.Increment(ref _databases)}";
        await CopyAsync(source, name);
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
