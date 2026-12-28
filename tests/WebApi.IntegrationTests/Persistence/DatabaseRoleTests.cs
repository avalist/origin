using Npgsql;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Persistence;

public sealed class DatabaseRoleTests(DatabaseFixture database) : DatabaseTest(database)
{
    [Fact]
    public async Task EachRoleConnectsOnlyToItsOwnDatabase()
    {
        Assert.Equal(["business_app"], await DatabaseFixture.QueryAsync(Database.App, "SELECT current_user::text"));
        Assert.Equal(["business_migrator"], await DatabaseFixture.QueryAsync(Database.Migrator, "SELECT current_user::text"));
        Assert.Equal(["business_worker"], await DatabaseFixture.QueryAsync(Database.Worker, "SELECT current_user::text"));
        Assert.Equal(["cms_app"], await DatabaseFixture.QueryAsync(Database.Cms, "SELECT current_user::text"));

        await AssertDeniedAsync(WithDatabase(Database.App, "cmsdb"), "SELECT 1");
        await AssertDeniedAsync(WithDatabase(Database.Worker, "cmsdb"), "SELECT 1");
        await AssertDeniedAsync(WithDatabase(Database.Migrator, "cmsdb"), "SELECT 1");
        await AssertDeniedAsync(WithDatabase(Database.Cms, "businessdb"), "SELECT 1");
    }

    [Fact]
    public async Task ApiRoleReadsAndWritesRows()
    {
        await DatabaseFixture.ExecuteAsync(Database.App, """
            INSERT INTO reference.items (id, name, quantity) VALUES (gen_random_uuid(), 'first', 1), (gen_random_uuid(), 'second', 2);
            UPDATE reference.items SET quantity = 3 WHERE name = 'first';
            DELETE FROM reference.items WHERE name = 'second';
            """);

        Assert.Equal(["first 3"], await DatabaseFixture.QueryAsync(Database.App, "SELECT name || ' ' || quantity FROM reference.items"));
    }

    [Theory]
    [InlineData("CREATE SCHEMA extra")]
    [InlineData("CREATE TABLE public.extra (id int)")]
    [InlineData("CREATE TABLE reference.extra (id int)")]
    [InlineData("CREATE TEMPORARY TABLE extra (id int)")]
    [InlineData("ALTER TABLE reference.items ADD COLUMN extra int")]
    [InlineData("DROP TABLE reference.items")]
    [InlineData("TRUNCATE reference.items")]
    [InlineData("DROP SCHEMA reference CASCADE")]
    public async Task ApiAndWorkerRolesCannotChangeTheSchema(string sql)
    {
        await AssertDeniedAsync(Database.App, sql);
        await AssertDeniedAsync(Database.Worker, sql);
    }

    [Theory]
    [InlineData("UPDATE audit.records SET reason = 'changed'")]
    [InlineData("DELETE FROM audit.records")]
    [InlineData("TRUNCATE audit.records")]
    [InlineData("UPDATE operations.stage_history SET reason = 'changed'")]
    [InlineData("DELETE FROM operations.stage_history")]
    [InlineData("TRUNCATE operations.stage_history")]
    [InlineData("SET ROLE business_migrator")]
    [InlineData("CREATE ROLE extra")]
    public Task WorkerRoleCannotAlterHistoryOrGainRights(string sql) => AssertDeniedAsync(Database.Worker, sql);

    [Fact]
    public async Task MigrationRoleChangesTheSchemaAndTheApiRoleCanUseTheResult()
    {
        await DatabaseFixture.ExecuteAsync(Database.Migrator, "CREATE TABLE reference.extra (id int generated always as identity, name text)");

        await DatabaseFixture.ExecuteAsync(Database.App, "INSERT INTO reference.extra (name) VALUES ('row')");

        Assert.Equal(["row"], await DatabaseFixture.QueryAsync(Database.App, "SELECT name FROM reference.extra"));
    }

    private static async Task AssertDeniedAsync(string connectionString, string sql)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(() => DatabaseFixture.ExecuteAsync(connectionString, sql));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }

    private static string WithDatabase(string connectionString, string database) =>
        new NpgsqlConnectionStringBuilder(connectionString) { Database = database }.ConnectionString;
}
