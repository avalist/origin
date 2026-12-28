using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Origin.BuildingBlocks.Outbox;

/// <summary>Runs the handlers of one claimed item and records how it ended.</summary>
internal sealed partial class EventProcessor(
    HandlerRegistry handlers, IServiceScopeFactory scopes, IOptions<OutboxOptions> options, OutboxMetrics metrics,
    ILogger<EventProcessor> logger)
{
    private const int MaxErrorLength = 200;

    private static readonly ActivitySource Source = new(OutboxExtensions.ActivitySourceName);

    /// <summary>Never throws. An item without a recorded result returns when its lease ends.</summary>
    /// <param name="store">The outbox that holds the item.</param>
    /// <param name="message">The claimed item.</param>
    /// <param name="abandon">Ends work that a stopping worker can no longer wait for.</param>
    public async Task ProcessAsync(OutboxStore store, OutboxMessage message, CancellationToken abandon)
    {
        // Continues the trace of the request that published the event.
        Activity.Current = null;
        _ = ActivityContext.TryParse(message.TraceParent, null, isRemote: true, out var parent);
        using var activity = Source.StartActivity($"process {message.Type}", ActivityKind.Consumer, parent);
        try
        {
            var failures = await RunHandlersAsync(store, message, abandon);
            if (failures.Count > 0)
                activity?.SetStatus(ActivityStatusCode.Error);
            var (recorded, outcome) = await RecordAsync(store, message, failures);
            if (recorded)
                metrics.Ended(store.Module, outcome);
            else
                LogLeaseLost(logger, message.Id, message.Type);
        }
        catch (LeaseLostException)
        {
            LogLeaseLost(logger, message.Id, message.Type);
        }
        catch (Exception exception)
        {
            activity?.SetStatus(ActivityStatusCode.Error);
            LogNotRecorded(logger, message.Id, message.Type, Describe(exception));
        }
    }

    private async Task<List<Failure>> RunHandlersAsync(OutboxStore store, OutboxMessage message, CancellationToken abandon)
    {
        var registered = handlers.For(message.Type);
        // The API may be newer than this worker for a while, so this is retried like any other failure.
        if (registered.Count == 0)
            return [new Failure("unknown_type", Permanent: false)];

        var delivery = new EventDelivery(message.Id, message.Attempts, token => store.HoldsLeaseAsync(message, token));
        List<Failure> failures = [];
        foreach (var handler in registered)
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(abandon);
            limit.CancelAfter(options.Value.HandlerTimeout);
            try
            {
                await RunAsync(handler, message, delivery, limit.Token);
            }
            catch (Exception exception) when (exception is not LeaseLostException && !abandon.IsCancellationRequested)
            {
                // The others still run, and their receipts stop them from running again.
                failures.Add(exception switch
                {
                    EventFailedException known => new Failure(known.Code, known.Permanent),
                    OperationCanceledException when limit.IsCancellationRequested => new Failure("timeout", Permanent: false),
                    _ => new Failure($"handler_failed {Describe(exception)}", Permanent: false)
                });
            }
        }

        return failures;
    }

    private async Task RunAsync(
        HandlerRegistration handler, OutboxMessage message, EventDelivery delivery, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var context = (DbContext)scope.ServiceProvider.GetRequiredService(handler.ContextType);
        if (await HasReceiptAsync(context, handler, message, cancellationToken))
            return;

        await handler.HandleAsync(scope.ServiceProvider, message.Payload, delivery, cancellationToken);
        context.Add(new HandlerReceipt { EventId = message.Id, Handler = handler.Name });
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // If the same event was handled at the same time, the other run counts and nothing here was saved.
            if (!await HasReceiptAsync(context, handler, message, cancellationToken))
                throw;
        }
    }

    private static Task<bool> HasReceiptAsync(
        DbContext context, HandlerRegistration handler, OutboxMessage message, CancellationToken cancellationToken) =>
        context.Set<HandlerReceipt>().AsNoTracking()
            .AnyAsync(row => row.EventId == message.Id && row.Handler == handler.Name, cancellationToken);

    private async Task<(bool Recorded, WorkOutcome Outcome)> RecordAsync(OutboxStore store, OutboxMessage message, List<Failure> failures)
    {
        if (failures.Count == 0)
            return (await store.FinishAsync(message), WorkOutcome.Processed);

        // One handler that can still succeed is reason enough to try again.
        var failure = failures.Find(item => !item.Permanent) ?? failures[0];
        var code = failure.Code.Length > MaxErrorLength ? failure.Code[..MaxErrorLength] : failure.Code;
        if (failure.Permanent || message.Attempts >= options.Value.MaxAttempts)
        {
            LogFailed(logger, message.Id, message.Type, message.Attempts, code);
            return (await store.FailAsync(message, code), WorkOutcome.Failed);
        }

#pragma warning disable CA5394, S2245 // Spreads retries. Nothing depends on it being hard to guess.
        var delay = options.Value.DelayAfter(message.Attempts, Random.Shared.NextDouble());
#pragma warning restore CA5394, S2245
        LogRetry(logger, message.Id, message.Type, message.Attempts, code);
        return (await store.RetryAsync(message, code, delay), WorkOutcome.Retried);
    }

    /// <summary>Messages can repeat stored values, so only the type and SQLSTATE are kept.</summary>
    internal static string Describe(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbException { SqlState: { } state })
                return $"{exception.GetType().Name} {state}";
        }

        return exception.GetType().Name;
    }

    private sealed record Failure(string Code, bool Permanent);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Event {EventId} of type {EventType} failed on attempt {Attempt} and will be retried: {ErrorCode}")]
    private static partial void LogRetry(ILogger logger, Guid eventId, string eventType, int attempt, string errorCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Event {EventId} of type {EventType} failed for good on attempt {Attempt}: {ErrorCode}")]
    private static partial void LogFailed(ILogger logger, Guid eventId, string eventType, int attempt, string errorCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Event {EventId} of type {EventType} is held by another worker, so this result was dropped")]
    private static partial void LogLeaseLost(ILogger logger, Guid eventId, string eventType);

    [LoggerMessage(Level = LogLevel.Error, Message = "The result of event {EventId} of type {EventType} was not recorded, so it returns when its lease ends: {ErrorCode}")]
    private static partial void LogNotRecorded(ILogger logger, Guid eventId, string eventType, string errorCode);
}
