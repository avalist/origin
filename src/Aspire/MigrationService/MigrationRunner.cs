using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Modules;

namespace Origin.MigrationService;

/// <summary>Applies the migrations of each module in list order and stops at the first failure.</summary>
internal sealed partial class MigrationRunner(
    IReadOnlyList<IModule> modules, string connectionString, ILogger<MigrationRunner> logger)
{
    public async Task<bool> RunAsync(CancellationToken cancellationToken)
    {
        foreach (var module in modules)
        {
            var name = module.GetType().Name;
            try
            {
                LogMigrating(name);
                await module.MigrateAsync(connectionString, cancellationToken);
            }
            catch (Exception exception)
            {
                LogFailed(exception, name);
                return false;
            }
        }

        LogCompleted();
        return true;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying migrations for {Module}.")]
    private partial void LogMigrating(string module);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Migrations for {Module} failed.")]
    private partial void LogFailed(Exception exception, string module);

    [LoggerMessage(Level = LogLevel.Information, Message = "All migrations are applied.")]
    private partial void LogCompleted();
}
