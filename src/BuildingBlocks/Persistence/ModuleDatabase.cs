using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Origin.BuildingBlocks.Persistence;

/// <summary>The database setup every module shares: one schema and one migration history table per module.</summary>
public static class ModuleDatabase
{
    /// <summary>The API connection. Its role can change rows but not the schema.</summary>
    public const string ConnectionName = "businessdb";

    /// <summary>The MigrationService connection. Its role owns the module schemas.</summary>
    public const string MigrationsConnectionName = "businessdb-migrations";

    public const string MigrationsHistoryTable = "__ef_migrations_history";

    // Any fixed number works, as long as every migration runner uses the same one.
    private const long MigrationLockKey = 7_406_352_118;

    public static string GetRequiredConnectionString(this IConfiguration configuration, string name)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return configuration.GetConnectionString(name)
            ?? throw new InvalidOperationException($"Connection string '{name}' is required.");
    }

    public static IServiceCollection AddModuleDbContext<TContext>(
        this IServiceCollection services, IConfiguration configuration, string schema)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        var connectionString = configuration.GetRequiredConnectionString(ConnectionName);
        return services.AddDbContext<TContext>(options => options.UseModuleDatabase(connectionString, schema));
    }

    public static DbContextOptions<TContext> CreateOptions<TContext>(string connectionString, string schema)
        where TContext : DbContext
    {
        var options = new DbContextOptionsBuilder<TContext>();
        options.UseModuleDatabase(connectionString, schema);
        return options.Options;
    }

    /// <summary>
    /// Applies the module's migrations while holding one lock for the whole run. EF Core releases its own lock
    /// between migrations, so a second runner could otherwise apply a migration that has just been applied.
    /// </summary>
    public static async Task MigrateAsync<TContext>(
        string connectionString, string schema, Func<DbContextOptions<TContext>, TContext> create, CancellationToken cancellationToken)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(create);

        // Without pooling, closing the connection ends the session, which always releases the lock.
        var lockConnectionString = new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false }.ConnectionString;
        await using var connection = new NpgsqlConnection(lockConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var acquire = new NpgsqlCommand("SELECT pg_advisory_lock(@key)", connection);
        acquire.Parameters.AddWithValue("key", MigrationLockKey);
        acquire.CommandTimeout = 0; // Another runner may hold the lock for a long migration.
        await acquire.ExecuteNonQueryAsync(cancellationToken);

        await using var context = create(CreateOptions<TContext>(connectionString, schema));
        await context.Database.MigrateAsync(cancellationToken);
    }

    private static void UseModuleDatabase(this DbContextOptionsBuilder options, string connectionString, string schema) =>
        options.UseNpgsql(connectionString, postgres => postgres.MigrationsHistoryTable(MigrationsHistoryTable, schema))
            .UseSnakeCaseNamingConvention();
}
