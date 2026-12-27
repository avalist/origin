using System.Diagnostics;
using Origin.BuildingBlocks.Persistence;

namespace Origin.WebApi.IntegrationTests.Common;

internal static class CliProcess
{
    /// <summary>Runs the real OperatorCli executable, in the default Production environment.</summary>
    public static Task<(int ExitCode, string Output, string Errors)> RunAsync(
        string connectionString, CancellationToken cancellationToken, params string[] arguments) =>
        RunInAsync(environment: null, connectionString, cancellationToken, arguments);

    /// <summary>Runs it in a named environment. Development also validates every service registration.</summary>
    public static async Task<(int ExitCode, string Output, string Errors)> RunInAsync(
        string? environment, string connectionString, CancellationToken cancellationToken, params string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet", [Path.Combine(AppContext.BaseDirectory, "Origin.OperatorCli.dll"), .. arguments])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.Environment[$"ConnectionStrings__{ModuleDatabase.ConnectionName}"] = connectionString;
        start.Environment.Remove("DOTNET_ENVIRONMENT");
        if (environment is not null)
            start.Environment["DOTNET_ENVIRONMENT"] = environment;

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errors = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        return (process.ExitCode, await output, await errors);
    }
}
