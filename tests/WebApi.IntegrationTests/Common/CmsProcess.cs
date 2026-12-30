using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using Npgsql;

namespace Origin.WebApi.IntegrationTests.Common;

/// <summary>Runs the production build of the CMS. Build it first with `npm run build --workspace @origin/cms` in src/Frontend.</summary>
internal sealed class CmsProcess : IAsyncDisposable
{
    private static readonly string Frontend = Path.Combine(FindRoot(), "src", "Frontend");
    private static readonly string App = Path.Combine(Frontend, "apps", "cms");

    private readonly Process _process;
    private readonly ConcurrentQueue<string> _output = new();
    private readonly Thread[] _readers;
    private bool _disposed;

    private CmsProcess(Process process, Uri address)
    {
        _process = process;
        // APIs under test trace this process. Their trace header would replace the one that a test sends.
        Client = new HttpClient(new SocketsHttpHandler { ActivityHeadersPropagator = null }) { BaseAddress = address };
        // Process.BeginOutputReadLine reads on the thread pool, which other tests can keep busy for many seconds.
        _readers = [.. new[] { process.StandardOutput, process.StandardError }.Select(Read)];
    }

    /// <summary>The key that the CMS accepts now.</summary>
    public static string Key { get; } = RandomNumberGenerator.GetHexString(48);

    /// <summary>The key that will replace it. The CMS already accepts it.</summary>
    public static string NextKey { get; } = RandomNumberGenerator.GetHexString(48);

    /// <summary>Sends no key and no brand by itself.</summary>
    public HttpClient Client { get; }

    /// <summary>Everything the process has printed so far.</summary>
    public string Output => string.Join('\n', _output);

    public static async Task MigrateAsync(string connectionString)
    {
        using var process = Start(connectionString, [], Path.Combine("payload", "bin.js"), "migrate");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"The CMS migrations ended with exit code {process.ExitCode}. {await output}{await errors}");
    }

    /// <summary>Waits until the process answers, even if its database does not. A null value removes a setting.</summary>
    public static async Task<CmsProcess> StartAsync(string connectionString, params (string Name, string? Value)[] settings)
    {
        ThrowIfNotBuilt();
        var port = FindFreePort();
        var process = Start(connectionString, settings, Path.Combine("next", "dist", "bin", "next"),
            "start", "--hostname", "127.0.0.1", "--port", $"{port}");
        var cms = new CmsProcess(process, new Uri($"http://127.0.0.1:{port}"));

        for (var start = Stopwatch.StartNew(); start.Elapsed < TimeSpan.FromSeconds(60) && !process.HasExited;)
        {
            try
            {
                using var response = await cms.Client.GetAsync(new Uri("/health", UriKind.Relative));
                return cms;
            }
            catch (HttpRequestException)
            {
                // Not listening yet.
                await Task.Delay(100);
            }
        }

        // This also waits for the last lines of output.
        await cms.DisposeAsync();
        throw new InvalidOperationException($"The CMS did not start. {cms.Output}");
    }

    /// <summary>A test can also call this early, to take the CMS away.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;
        _disposed = true;
        Client.Dispose();
        if (!_process.HasExited)
            _process.Kill(entireProcessTree: true);
        await _process.WaitForExitAsync();
        foreach (var reader in _readers)
            reader.Join();
        _process.Dispose();
    }

    private Thread Read(StreamReader stream)
    {
        var reader = new Thread(() =>
        {
            while (stream.ReadLine() is { } line)
                _output.Enqueue(line);
        }) { IsBackground = true };
        reader.Start();
        return reader;
    }

    private static Process Start(
        string connectionString, (string Name, string? Value)[] settings, string script, params string[] arguments)
    {
        var database = new NpgsqlConnectionStringBuilder(connectionString);
        var start = new ProcessStartInfo("node", [Path.Combine(Frontend, "node_modules", script), .. arguments])
        {
            WorkingDirectory = App,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        (string Name, string? Value)[] defaults =
        [
            ("PGHOST", database.Host), ("PGPORT", $"{database.Port}"), ("PGDATABASE", database.Database),
            ("PGUSER", database.Username), ("PGPASSWORD", database.Password),
            ("CMS_KEY", Key), ("CMS_KEY_NEXT", NextKey), ("PAYLOAD_SECRET", new string('s', 32)),
            ("NEXT_TELEMETRY_DISABLED", "1")
        ];
        foreach (var (name, value) in defaults.Concat(settings))
            start.Environment[name] = value;

        return Process.Start(start)!;
    }

    private static void ThrowIfNotBuilt()
    {
        var build = new FileInfo(Path.Combine(App, ".next", "BUILD_ID"));
        var sources = Directory.EnumerateFiles(Path.Combine(App, "src"), "*", SearchOption.AllDirectories)
            .Concat(["package.json", "next.config.ts", "tsconfig.json"]).Select(file => Path.Combine(App, file));
        if (!build.Exists || sources.Any(file => File.GetLastWriteTimeUtc(file) > build.LastWriteTimeUtc))
            throw new InvalidOperationException("The CMS build is missing or older than its sources. Run `npm run build --workspace @origin/cms` in src/Frontend.");
    }

    private static int FindFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Origin.slnx")))
            directory = directory.Parent;

        return directory?.FullName ?? throw new InvalidOperationException("Origin.slnx was not found above the test output.");
    }
}
