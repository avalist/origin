using Origin.BuildingBlocks.Persistence;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Persistence;

public sealed class MigrationTests(DatabaseFixture server)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task MigrationServiceAppliesMigrationsAndExitsWithZero()
    {
        await using var database = await server.CreateDatabaseAsync(migrated: false);

        var (exitCode, output) = await MigrationProcess.RunAsync(database.Migrator, CancellationToken);

        Assert.True(exitCode == 0, output);
        Assert.Equal(3, (await AppliedAsync(database, "identity")).Count);
        Assert.Single(await AppliedAsync(database, "audit"));
        Assert.Equal(2, (await AppliedAsync(database, "operations")).Count);
        Assert.Equal(2, (await AppliedAsync(database, "notification")).Count);
        Assert.Single(await AppliedAsync(database, "seller"));
    }

    [Fact]
    public async Task FailedMigrationExitsWithNonzeroAndDoesNotLogThePassword()
    {
        await using var database = await server.CreateDatabaseAsync(migrated: false);

        // The API role cannot create a schema, so the first migration fails.
        var (exitCode, output) = await MigrationProcess.RunAsync(database.App, CancellationToken);

        Assert.Equal(1, exitCode);
        Assert.Contains("IdentityModule", output, StringComparison.Ordinal);
        Assert.DoesNotContain(new Npgsql.NpgsqlConnectionStringBuilder(database.App).Password!, output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConcurrentMigrationServicesLeaveOneCorrectSchema()
    {
        await using var database = await server.CreateDatabaseAsync(migrated: false);

        var results = await Task.WhenAll(
            MigrationProcess.RunAsync(database.Migrator, CancellationToken),
            MigrationProcess.RunAsync(database.Migrator, CancellationToken));

        Assert.All(results, result => Assert.True(result.ExitCode == 0, result.Output));
        Assert.Equal(3, (await AppliedAsync(database, "identity")).Count);
    }

    private static Task<IReadOnlyList<string>> AppliedAsync(TestDatabase database, string schema) => DatabaseFixture.QueryAsync(
        database.Migrator, $"SELECT migration_id FROM {schema}.{ModuleDatabase.MigrationsHistoryTable}");
}
