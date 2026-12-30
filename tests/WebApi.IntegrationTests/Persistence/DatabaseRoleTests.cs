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

    [Theory]
    [InlineData("CREATE TABLE public.extra (id int)")]
    [InlineData("DROP TABLE reference.items")]
    public async Task ApiAndWorkerRolesCannotChangeTheSchema(string sql)
    {
        await AssertDeniedAsync(Database.App, sql);
        await AssertDeniedAsync(Database.Worker, sql);
    }

    [Theory]
    [InlineData("UPDATE operations.stage_history SET reason = 'changed'")]
    [InlineData("SET ROLE business_migrator")]
    public Task WorkerRoleCannotAlterHistoryOrGainRights(string sql) => AssertDeniedAsync(Database.Worker, sql);

    /// <summary>TF-11-TC03. The CMS login gets its rights only from what the CMS migrations create.</summary>
    [Theory]
    [InlineData("CREATE TABLE public.extra (id int)")]
    [InlineData("CREATE SCHEMA extra")]
    [InlineData("SET ROLE cms_migrator")]
    public Task CmsRoleCannotChangeTheSchema(string sql) => AssertDeniedAsync(Database.Cms, sql);

    private static async Task AssertDeniedAsync(string connectionString, string sql)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(() => DatabaseFixture.ExecuteAsync(connectionString, sql));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }

    private static string WithDatabase(string connectionString, string database) =>
        new NpgsqlConnectionStringBuilder(connectionString) { Database = database }.ConnectionString;
}
