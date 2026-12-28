using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;

namespace Origin.WebApi.IntegrationTests.Outbox;

/// <summary>Short times, so that leases and retries end within a test.</summary>
internal sealed record WorkerSettings
{
    public TimeSpan Lease { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan HandlerTimeout { get; init; } = TimeSpan.FromSeconds(10);
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromMilliseconds(20);
    public TimeSpan ShutdownGrace { get; init; } = TimeSpan.FromSeconds(10);
    public string Hold { get; init; } = "off";
    public string Period { get; init; } = "period-1";

    public string[] Arguments(string connectionString) =>
    [
        "--environment=Development", "--urls=http://127.0.0.1:0", $"--ConnectionStrings:businessdb={connectionString}",
        $"--{RecoverySettings.EnvironmentKey}=test", $"--{RecoverySettings.HoldKey}={Hold}",
        $"--{RecoverySettings.PeriodKey}={Period}", Option(nameof(OutboxOptions.PollInterval), TimeSpan.FromMilliseconds(50)),
        Option(nameof(OutboxOptions.Lease), Lease), Option(nameof(OutboxOptions.HandlerTimeout), HandlerTimeout),
        Option(nameof(OutboxOptions.RetryDelay), RetryDelay), Option(nameof(OutboxOptions.MaxRetryDelay), RetryDelay * 2),
        Option(nameof(OutboxOptions.ShutdownGrace), ShutdownGrace)
    ];

    private static string Option(string name, TimeSpan value) =>
        $"--{OutboxOptions.Section}:{name}={value.ToString("c", CultureInfo.InvariantCulture)}";
}

/// <summary>The test worker in a process of its own, so that it can be killed.</summary>
internal sealed partial class Worker : IAsyncDisposable
{
    private readonly Process _process;
    private readonly ConcurrentQueue<string> _output = new();

    public Worker(string connectionString, WorkerSettings? settings = null)
    {
        var start = new ProcessStartInfo("dotnet",
            [Path.Combine(AppContext.BaseDirectory, "Origin.BackgroundJobs.TestWorker.dll"), .. (settings ?? new WorkerSettings()).Arguments(connectionString)])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.Environment.Remove("OTEL_EXPORTER_OTLP_ENDPOINT");
        _process = Process.Start(start)!;
        _process.OutputDataReceived += (_, line) => _output.Enqueue(line.Data ?? "");
        _process.ErrorDataReceived += (_, line) => _output.Enqueue(line.Data ?? "");
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();
    }

    public int Id => _process.Id;

    public bool HasExited => _process.HasExited;

    public string Output => string.Join('\n', _output);

    public async Task KillAsync()
    {
        _process.Kill();
        await _process.WaitForExitAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>The status of an endpoint, or null while the worker is still starting.</summary>
    public async Task<HttpStatusCode?> StatusAsync(string path)
    {
        if (Address().Match(Output) is not { Success: true } address)
            return null;

        using var client = new HttpClient();
        using var response = await client.GetAsync(new Uri(address.Groups[1].Value + path), TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    public async ValueTask DisposeAsync()
    {
        if (!_process.HasExited)
        {
            _process.Kill();
            await _process.WaitForExitAsync(CancellationToken.None);
        }

        _process.Dispose();
    }

    [GeneratedRegex(@"Now listening on: (http://\S+)")]
    private static partial Regex Address();
}
