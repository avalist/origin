using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Origin.BuildingBlocks.Persistence;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.ReferenceModule.Domain;
using Origin.WebApi.IntegrationTests.ReferenceModule.Infrastructure;

namespace Origin.WebApi.IntegrationTests.Persistence;

[Collection("Database")]
public sealed class MigrationTests(DatabaseFixture database)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private const string Tables = """
        SELECT table_schema || '.' || table_name FROM information_schema.tables
        WHERE table_schema NOT IN ('pg_catalog', 'information_schema') ORDER BY 1
        """;

    [Fact]
    public async Task EachModuleHasItsOwnSchemaAndHistoryTable()
    {
        await database.ResetAsync();
        Assert.Equal(
            [
                "audit.__ef_migrations_history", "audit.records", "identity.__ef_migrations_history",
                "identity.data_protection_keys", "identity.recovery_codes", "identity.role_claims", "identity.roles",
                "identity.sessions", "identity.setup_codes", "identity.user_claims", "identity.user_logins",
                "identity.user_roles", "identity.user_tokens", "identity.users",
                "notification.__ef_migrations_history", "notification.email_attempts", "notification.emails",
                "notification.handler_receipts", "notification.notices", "notification.outbox_messages",
                "operations.__ef_migrations_history", "operations.outbox_messages", "operations.stage_history",
                "operations.stage_states",
                "reference.__ef_migrations_history", "reference.brand_notes", "reference.items",
                "seller.__ef_migrations_history", "seller.brands", "seller.invitation_sends", "seller.invitations",
                "seller.membership_rights", "seller.memberships", "seller.outbox_messages"
            ],
            await DatabaseFixture.QueryAsync(database.Migrator, Tables));
        Assert.Equal(3, (await AppliedAsync("identity")).Count);
        Assert.Single(await AppliedAsync("audit"));
        Assert.Equal(2, (await AppliedAsync("operations")).Count);
        Assert.Equal(2, (await AppliedAsync("notification")).Count);
        Assert.Single(await AppliedAsync("seller"));
        Assert.Equal(3, (await AppliedAsync("reference")).Count);
    }

    [Fact]
    public async Task MigrationServiceAppliesMigrationsAndExitsWithZero()
    {
        await database.DropSchemasAsync();

        var (exitCode, output) = await MigrationProcess.RunAsync(database.Migrator, CancellationToken);

        Assert.True(exitCode == 0, output);
        Assert.Equal(3, (await AppliedAsync("identity")).Count);
        Assert.Single(await AppliedAsync("audit"));
        Assert.Equal(2, (await AppliedAsync("operations")).Count);
        Assert.Equal(2, (await AppliedAsync("notification")).Count);
        Assert.Single(await AppliedAsync("seller"));
    }

    [Fact]
    public async Task FailedMigrationExitsWithNonzeroAndDoesNotLogThePassword()
    {
        await database.DropSchemasAsync();

        // The API role cannot create a schema, so the first migration fails.
        var (exitCode, output) = await MigrationProcess.RunAsync(database.App, CancellationToken);

        Assert.Equal(1, exitCode);
        Assert.Contains("IdentityModule", output, StringComparison.Ordinal);
        Assert.DoesNotContain(new Npgsql.NpgsqlConnectionStringBuilder(database.App).Password!, output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConcurrentMigrationServicesLeaveOneCorrectSchema()
    {
        await database.DropSchemasAsync();

        var results = await Task.WhenAll(
            MigrationProcess.RunAsync(database.Migrator, CancellationToken),
            MigrationProcess.RunAsync(database.Migrator, CancellationToken));

        Assert.All(results, result => Assert.True(result.ExitCode == 0, result.Output));
        Assert.Equal(3, (await AppliedAsync("identity")).Count);
    }

    [Fact]
    [Trait("Category", "Stress")]
    public async Task ConcurrentRunnersApplyTablesOnce()
    {
        // Repeated, because a race may not show on the first attempt.
        for (var attempt = 0; attempt < 10; attempt++)
        {
            await database.DropSchemasAsync();

            await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
            {
                foreach (var module in DatabaseFixture.Modules)
                    await module.MigrateAsync(database.Migrator, CancellationToken);
            }, CancellationToken)));

            Assert.Equal(3, (await AppliedAsync("identity")).Count);
            Assert.Equal(3, (await AppliedAsync("reference")).Count);
        }
    }

    [Fact]
    public async Task ExpandMigrationKeepsThePreviousModelWorkingAndCanBeRevertedAndReapplied()
    {
        await database.ResetAsync();
        await using var current = ReferenceDbContext.Create(database.Migrator);
        var migrator = current.GetService<IMigrator>();
        var initial = current.Database.GetMigrations().First();
        await migrator.MigrateAsync(initial, CancellationToken);
        await AddWithPreviousModelAsync("before");

        await migrator.MigrateAsync(cancellationToken: CancellationToken);
        await AddWithPreviousModelAsync("after");
        await using (var api = ReferenceDbContext.Create(database.App))
        {
            api.Items.Add(new Item("new", 1) { Note = "note" });
            await api.SaveChangesAsync(CancellationToken);
        }

        await migrator.MigrateAsync(initial, CancellationToken);
        Assert.Equal(["after", "before", "new"], await NamesWithPreviousModelAsync());

        await migrator.MigrateAsync(cancellationToken: CancellationToken);
        await using var reapplied = ReferenceDbContext.Create(database.App);
        Assert.Equal(["after", "before", "new"],
            await reapplied.Items.OrderBy(item => item.Name).Select(item => item.Name).ToListAsync(CancellationToken));
    }

    private Task<IReadOnlyList<string>> AppliedAsync(string schema) => DatabaseFixture.QueryAsync(
        database.Migrator, $"SELECT migration_id FROM {schema}.{ModuleDatabase.MigrationsHistoryTable}");

    private async Task AddWithPreviousModelAsync(string name)
    {
        await using var context = CreatePreviousModel();
        context.Add(new Item(name, 1));
        await context.SaveChangesAsync(CancellationToken);
    }

    private async Task<List<string>> NamesWithPreviousModelAsync()
    {
        await using var context = CreatePreviousModel();
        var items = await context.Set<Item>().OrderBy(item => item.Name).ToListAsync(CancellationToken);
        return [.. items.Select(item => item.Name)];
    }

    private PreviousReferenceDbContext CreatePreviousModel() =>
        new(ModuleDatabase.CreateOptions<PreviousReferenceDbContext>(database.App, ReferenceDbContext.Schema));

    /// <summary>The model as it was before the expand migration: it does not know the note column.</summary>
    private sealed class PreviousReferenceDbContext(DbContextOptions<PreviousReferenceDbContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.HasDefaultSchema(ReferenceDbContext.Schema).Entity<Item>(item =>
            {
                item.ToTable("items");
                item.Ignore(row => row.Note);
                item.Property<uint>("Version").IsRowVersion();
            });
    }
}
