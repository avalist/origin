using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Stages;

namespace Origin.BuildingBlocks.Outbox;

/// <summary>
/// Claims due items and runs them side by side. Several workers can run at once. An item whose worker stopped
/// answering runs alone, because it may be the reason: otherwise it would use up the attempts of the items beside it.
/// </summary>
internal sealed partial class OutboxDispatcher : BackgroundService
{
    private static readonly TimeSpan CleanUpInterval = TimeSpan.FromHours(1);
    private static readonly TimeSpan MeasureInterval = TimeSpan.FromSeconds(15);

    private readonly EventProcessor _processor;
    private readonly RecoverySettings _recovery;
    private readonly DispatcherHealth _health;
    private readonly OutboxMetrics _metrics;
    private readonly TimeProvider _time;
    private readonly ILogger<OutboxDispatcher> _logger;
    private readonly OutboxOptions _options;
    private readonly string _connectionString;
    private readonly List<OutboxStore> _stores;

    private readonly List<Task> _running = [];
    private readonly CancellationTokenSource _abandon = new();
    private bool _runningAlone;
    private int _nextStore;
    private long? _lastCleanUp;
    private long? _lastMeasured;

    public OutboxDispatcher(
        IEnumerable<OutboxSource> sources, IServiceScopeFactory scopes, EventProcessor processor, RecoverySettings recovery,
        IOptions<OutboxOptions> options, IConfiguration configuration, DispatcherHealth health, OutboxMetrics metrics,
        TimeProvider time, ILogger<OutboxDispatcher> logger)
    {
        _processor = processor;
        _recovery = recovery;
        _health = health;
        _metrics = metrics;
        _time = time;
        _logger = logger;
        _options = options.Value;
        _connectionString = configuration.GetRequiredConnectionString(ModuleDatabase.ConnectionName);
        _stores = [.. sources.Distinct().Select(source => new OutboxStore(scopes, source, recovery.Period, _options))];
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_recovery.Hold != RecoveryHold.Off)
            LogHold(_logger, _recovery.Hold);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunRoundAsync();
                _health.RoundCompleted();
            }
            catch (Exception exception)
            {
                // Usually a lost database. The next round tries again.
                _health.RoundFailed();
                LogRoundFailed(_logger, EventProcessor.Describe(exception));
            }

            await WaitAsync(stoppingToken);
        }

        await DrainAsync();
    }

    public override void Dispose()
    {
        _abandon.Dispose();
        base.Dispose();
    }

    private async Task RunRoundAsync()
    {
        // Children of an unsampled activity are not exported. Polling would otherwise fill the traces.
        using var untraced = new System.Diagnostics.Activity("outbox poll") { ActivityTraceFlags = ActivityTraceFlags.None }.Start();

        _running.RemoveAll(task => task.IsCompleted);
        if (_running.Count == 0)
            _runningAlone = false;

        await MeasureAsync();

        // Nothing starts during a recovery hold, but the health check still needs an answer from the database.
        if (_recovery.Hold != RecoveryHold.Off || _stores.Count == 0)
        {
            await PingAsync();
            return;
        }

        List<OutboxStore> interrupted = [];
        foreach (var store in _stores)
        {
            var found = await store.CheckInterruptedAsync();
            _metrics.Ended(store.Module, WorkOutcome.Failed, found.Lost);
            if (found.Lost > 0)
                LogLost(_logger, found.Lost, store.Module);
            if (found.Waiting > 0)
                interrupted.Add(store);
        }

        if (_runningAlone)
            return;

        if (interrupted.Count > 0)
        {
            if (_running.Count == 0)
                _runningAlone = await StartAsync(interrupted[0], interrupted: true, count: 1) > 0;
            return;
        }

        // Each round starts with another module, so a busy one cannot keep the others waiting.
        _nextStore = (_nextStore + 1) % _stores.Count;
        for (var i = 0; i < _stores.Count && _running.Count < _options.Concurrency; i++)
            await StartAsync(_stores[(_nextStore + i) % _stores.Count], interrupted: false, _options.Concurrency - _running.Count);

        await CleanUpAsync();
    }

    private async Task<int> StartAsync(OutboxStore store, bool interrupted, int count)
    {
        var claimed = await store.ClaimAsync(interrupted, count);
        foreach (var message in claimed)
            _running.Add(Task.Run(() => _processor.ProcessAsync(store, message, _abandon.Token), CancellationToken.None));

        return claimed.Count;
    }

    private async Task CleanUpAsync()
    {
        if (_lastCleanUp is { } last && _time.GetElapsedTime(last) < CleanUpInterval)
            return;

        foreach (var store in _stores)
        {
            var deleted = await store.DeleteOldAsync();
            if (deleted > 0)
                LogDeleted(_logger, deleted, store.Module);
        }

        _lastCleanUp = _time.GetTimestamp();
    }

    /// <summary>Also runs during a hold, when work can wait for a long time.</summary>
    private async Task MeasureAsync()
    {
        if (_lastMeasured is { } last && _time.GetElapsedTime(last) < MeasureInterval)
            return;

        foreach (var store in _stores)
            _metrics.OldestWaiting(store.Module, await store.OldestWaitingAsync());
        _lastMeasured = _time.GetTimestamp();
    }

    private async Task PingAsync()
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(CancellationToken.None);
        await using var command = new NpgsqlCommand("SELECT 1", connection);
        await command.ExecuteScalarAsync(CancellationToken.None);
    }

    /// <summary>Waits until some work ends, the next poll is due or the worker stops.</summary>
    private async Task WaitAsync(CancellationToken stoppingToken)
    {
        using var ended = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        await Task.WhenAny([Task.Delay(_options.PollInterval, ended.Token), .. _running]);
        await ended.CancelAsync();
    }

    private async Task DrainAsync()
    {
        try
        {
            await Task.WhenAll(_running).WaitAsync(_options.ShutdownGrace, CancellationToken.None);
        }
        catch (TimeoutException)
        {
            LogAbandoned(_logger, _running.Count(task => !task.IsCompleted));
            await _abandon.CancelAsync();
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Background work is on hold. Recovery hold: {Hold}")]
    private static partial void LogHold(ILogger logger, RecoveryHold hold);

    [LoggerMessage(Level = LogLevel.Error, Message = "The dispatcher could not complete a round and will try again: {ErrorCode}")]
    private static partial void LogRoundFailed(ILogger logger, string errorCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Count} events of {Module} failed for good, because their worker was lost on every attempt")]
    private static partial void LogLost(ILogger logger, int count, string module);

    [LoggerMessage(Level = LogLevel.Information, Message = "Deleted {Count} old processed events of {Module}")]
    private static partial void LogDeleted(ILogger logger, int count, string module);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Stopping with {Count} events unfinished. They return when their leases end")]
    private static partial void LogAbandoned(ILogger logger, int count);
}
