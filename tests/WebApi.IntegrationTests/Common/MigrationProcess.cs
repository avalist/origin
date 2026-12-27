using System.Diagnostics;
using Origin.BuildingBlocks.Persistence;

namespace Origin.WebApi.IntegrationTests.Common;

internal static class MigrationProcess
{
    /// <summary>Runs the real MigrationService executable and returns its exit code and output.</summary>
    public static async Task<(int ExitCode, string Output)> RunAsync(string connectionString, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo("dotnet", [Path.Combine(AppContext.BaseDirectory, "Origin.MigrationService.dll")])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.Environment[$"ConnectionStrings__{ModuleDatabase.MigrationsConnectionName}"] = connectionString;

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        return (process.ExitCode, await output + await error);
    }
}
