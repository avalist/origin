using Npgsql;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Persistence;

public sealed class DatabaseRoleTests(DatabaseFixture database) : DatabaseTest(database)
{
    [Fact]
    public async Task EachRoleConnectsWithItsOwnLogin()
    {
        Assert.Equal(["business_app"], await DatabaseFixture.QueryAsync(Database.App, "SELECT current_user::text"));
        Assert.Equal(["business_migrator"], await DatabaseFixture.QueryAsync(Database.Migrator, "SELECT current_user::text"));
        Assert.Equal(["business_worker"], await DatabaseFixture.QueryAsync(Database.Worker, "SELECT current_user::text"));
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

    private static async Task AssertDeniedAsync(string connectionString, string sql)
    {
        var exception = await Assert.ThrowsAsync<PostgresException>(() => DatabaseFixture.ExecuteAsync(connectionString, sql));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }
}
