using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.WebApi.IntegrationTests.ReferenceModule;

namespace Origin.WebApi.IntegrationTests.Common;

/// <summary>Serves the reference module through the same API conventions as the real host, and captures its logs.</summary>
internal sealed class ApiTestHost : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly LogCollector _logs;

    private ApiTestHost(WebApplication app, LogCollector logs)
    {
        _app = app;
        _logs = logs;
        Client = app.GetTestClient();
    }

    public HttpClient Client { get; }

    public IReadOnlyCollection<(LogLevel Level, string Message, Exception? Exception)> Logs => _logs.Entries;

    public IServiceProvider Services => _app.Services;

    /// <summary><paramref name="configure"/> can add another module that the reference endpoints use.</summary>
    public static async Task<ApiTestHost> StartAsync(
        string connectionString, string environment, CancellationToken cancellationToken, Action<WebApplicationBuilder>? configure = null)
    {
        var logs = new LogCollector();
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Logging.AddProvider(logs);
        builder.Configuration.AddInMemoryCollection([new("ConnectionStrings:businessdb", connectionString)]);

        var module = new ReferenceTestModule();
        module.Register(builder);
        builder.Services.AddRouting();
        builder.Services.AddMessaging(module.Assembly);
        builder.Services.AddApiConventions();
        configure?.Invoke(builder);

        var app = builder.Build();
        app.UseApiProblems();
        var api = app.MapApi();
        module.MapEndpoints(api);
        api.MapGet("/reference/exception", string (string marker) => throw new InvalidOperationException($"secret {marker}"));
        api.MapPost("/reference/too-large", string () => throw new BadHttpRequestException("secret", StatusCodes.Status413PayloadTooLarge));
        foreach (var statusCode in (int[])[401, 403, 429])
            api.MapGet($"/reference/status/{statusCode}", () => TypedResults.StatusCode(statusCode));

        await app.StartAsync(cancellationToken);
        return new ApiTestHost(app, logs);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.DisposeAsync();
        _logs.Dispose();
    }

    private sealed class LogCollector : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
                Entries.Enqueue((logLevel, formatter(state, exception), exception));
        }

        public void Dispose()
        {
        }
    }
}
