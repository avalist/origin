using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using Origin.BuildingBlocks.Persistence;

namespace Origin.WebApi.Health;

internal sealed class PostgresReadinessCheck(IConfiguration configuration) : IHealthCheck
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private readonly string _connectionString =
        new NpgsqlConnectionStringBuilder(configuration.GetRequiredConnectionString(ModuleDatabase.ConnectionName))
        {
            Timeout = (int)Timeout.TotalSeconds,
            CommandTimeout = (int)Timeout.TotalSeconds
        }.ConnectionString;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT 1", connection);
        await command.ExecuteScalarAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
