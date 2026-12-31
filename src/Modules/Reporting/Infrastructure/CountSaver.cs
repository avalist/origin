using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using Origin.Modules.Reporting.Domain;
using Origin.Modules.Reporting.Infrastructure.Persistence;

namespace Origin.Modules.Reporting.Infrastructure;

/// <summary>
/// Saves the totals of this process every 2 seconds, and once more after the server has stopped taking requests.
/// This runs in the API and not in the worker, because the totals exist only in the memory of the API.
/// </summary>
internal sealed partial class CountSaver(
    PendingCounts counts, IServiceScopeFactory scopes, MarketingMetrics metrics, ILogger<CountSaver> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

    /// <summary>What is being saved. After a failure it stays here unchanged until its outcome is known.</summary>
    private Batch? _batch;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await SaveAsync();
        }
        catch (OperationCanceledException)
        {
            // Stopping. Hosted services stop after the server, so no more facts arrive.
        }

        await SaveAsync();
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        var left = (_batch?.Counts.Values.Sum() ?? 0) + counts.Take().Values.Sum();
        if (left > 0)
            Lose(left);
    }

    /// <summary>
    /// Finishes an earlier batch before it starts a new one. It takes no cancellation token, so that a shutdown
    /// does not interrupt a save halfway.
    /// </summary>
    private async Task SaveAsync()
    {
        if (_batch is not null && !await TrySaveAsync(_batch))
            return;

        _batch = null;
        var taken = counts.Take();
        if (taken.Count == 0)
            return;

        _batch = new Batch(taken);
        if (await TrySaveAsync(_batch))
            _batch = null;
    }

    /// <summary>Whether the batch is finished: saved, or given up.</summary>
    private async Task<bool> TrySaveAsync(Batch batch)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<ReportingDbContext>();
            if (batch.TransactionId is { } earlier)
            {
                // The earlier attempt failed, but it may have been saved and only its answer lost.
                switch (await StatusAsync(context, earlier))
                {
                    case "committed":
                        return true;
                    case "in progress":
                        return false;
                    case "aborted":
                        break;
                    default:
                        // Saving again could count it twice, so rather lose it.
                        Lose(batch.Counts.Values.Sum());
                        return true;
                }
            }

            await WriteAsync(context, batch);
            return true;
        }
        catch (Exception exception)
        {
            metrics.SaveFailed();
            LogSaveFailed(logger, exception.GetType().FullName);
            return false;
        }
    }

    private static async Task WriteAsync(ReportingDbContext context, Batch batch)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        // Known before anything is written, so that every failure from here on can be looked up.
        batch.TransactionId = await context.Database
            .SqlQuery<string>($"""SELECT pg_current_xact_id()::text AS "Value" """).SingleAsync();

        var rows = batch.Counts.ToList();
        Guid[] brands = [.. rows.Select(row => row.Key.BrandId)];
        DateOnly[] days = [.. rows.Select(row => row.Key.Day)];
        Guid[] products = [.. rows.Select(row => row.Key.ProductId)];
        string[] types = [.. rows.Select(row => row.Key.Type)];
        bool[] signedIn = [.. rows.Select(row => row.Key.SignedIn)];
        long[] added = [.. rows.Select(row => row.Value)];
        // Every instance locks rows in key order, so two instances cannot wait for each other.
        await context.Database.ExecuteSqlAsync($"""
            INSERT INTO reporting.daily_counts AS saved (brand_id, day, product_id, type, signed_in, count)
            SELECT * FROM unnest({brands}, {days}, {products}, {types}, {signedIn}, {added})
                AS batch (brand_id, day, product_id, type, signed_in, count)
            ORDER BY brand_id, day, product_id, type, signed_in
            ON CONFLICT (brand_id, day, product_id, type, signed_in) DO UPDATE SET count = saved.count + excluded.count
            """);
        await transaction.CommitAsync();
    }

    /// <summary>What became of a transaction, or null if PostgreSQL no longer knows.</summary>
    private static async Task<string?> StatusAsync(ReportingDbContext context, string transactionId)
    {
        try
        {
            return await context.Database
                .SqlQuery<string?>($"""SELECT pg_xact_status({transactionId}::xid8) AS "Value" """).SingleAsync();
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.InvalidParameterValue)
        {
            // The ID has not been given out yet, which can only be after the database was restored to an earlier time.
            return null;
        }
    }

    private void Lose(long count)
    {
        metrics.Lost(count);
        LogLost(logger, count);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not save marketing totals: {ExceptionType}")]
    private static partial void LogSaveFailed(ILogger logger, string? exceptionType);

    [LoggerMessage(Level = LogLevel.Error, Message = "Gave up {Count} marketing counts that were not saved")]
    private static partial void LogLost(ILogger logger, long count);

    private sealed class Batch(IReadOnlyDictionary<CountKey, long> counts)
    {
        public IReadOnlyDictionary<CountKey, long> Counts => counts;

        /// <summary>The latest transaction that tried to save it, or null if none has started.</summary>
        public string? TransactionId { get; set; }
    }
}
