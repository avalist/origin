using Npgsql;

namespace Origin.WebApi.IntegrationTests.Common;

/// <summary>One test's own database, with a connection for each role. Disposing it drops the database.</summary>
public sealed class TestDatabase(DatabaseFixture server, string name) : IAsyncDisposable
{
    public string App { get; } = Use(server.App, name);

    /// <summary>The login of the background worker.</summary>
    public string Worker { get; } = Use(server.Worker, name);

    public string Migrator { get; } = Use(server.Migrator, name);

    /// <summary>The superuser, for tests that take the database away from a role. It affects the whole server.</summary>
    public string Superuser => server.Superuser;

    public string Cms => server.Cms;

    /// <summary>The mail server, for sending. Every test shares it.</summary>
    public Uri Smtp => server.Smtp;

    /// <summary>The web page and API of the mail server, for reading what arrived.</summary>
    public Uri Mailpit => server.Mailpit;

    /// <summary>Removes every module schema. The migration role can do this because it owns them.</summary>
    public Task DropSchemasAsync() => DatabaseFixture.ExecuteAsync(
        Migrator, "DROP SCHEMA IF EXISTS identity, audit, operations, notification, seller, reference, jobs CASCADE");

    /// <summary>Also ends the connections that pools still hold, so that they do not add up over a run.</summary>
    public async ValueTask DisposeAsync() =>
        await DatabaseFixture.ExecuteAsync(server.Superuser, $"DROP DATABASE {name} WITH (FORCE)");

    internal static string Use(string connectionString, string database) =>
        new NpgsqlConnectionStringBuilder(connectionString) { Database = database }.ConnectionString;
}
