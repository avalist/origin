using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Origin.BuildingBlocks.Outbox;

/// <summary>How many interrupted items just failed, and how many can still run.</summary>
internal sealed record InterruptedItems(int Lost, int Waiting);

/// <summary>A module context with an outbox.</summary>
internal sealed record OutboxSource(Type ContextType);

// Statements are built only from constants and the table name in the model. Values are always parameters.
#pragma warning disable EF1002, S2077

/// <summary>
/// The statements that move items of one outbox. Each is short and commits alone, and times come from the database
/// clock, so differences between server clocks do not matter.
/// </summary>
internal sealed class OutboxStore(IServiceScopeFactory scopes, OutboxSource source, string? recoveryPeriod, OutboxOptions options)
{
    // Items from another recovery period never match, which keeps them quarantined.
    private const string Due =
        "processed_at IS NULL AND failed_at IS NULL AND next_attempt_at <= clock_timestamp() AND recovery_period = {0}";

    private const string Interrupted = "lease_until < clock_timestamp()";

    /// <summary>The module's schema.</summary>
    public string Module { get; } = ModuleOf(scopes, source);

    /// <summary>
    /// Fails the due items whose worker stopped answering and that have no attempts left, and counts the others.
    /// </summary>
    public Task<InterruptedItems> CheckInterruptedAsync() => UseAsync(async (context, table) =>
        (await context.Database.SqlQueryRaw<InterruptedItems>(
            $$"""
            WITH lost AS (
                UPDATE {{table}} SET failed_at = clock_timestamp(), error_code = 'worker_lost', lease_id = NULL, lease_until = NULL
                WHERE {{Due}} AND {{Interrupted}} AND attempts >= {1}
                RETURNING id
            )
            SELECT (SELECT count(*)::int FROM lost) AS lost,
                (SELECT count(*)::int FROM {{table}} WHERE {{Due}} AND {{Interrupted}} AND attempts < {1}) AS waiting
            """, recoveryPeriod!, options.MaxAttempts).ToListAsync())[0]);

    /// <summary>
    /// Takes due items and counts an attempt for each, so that a crash counts too. Workers that ask at the same time
    /// get different items. MATERIALIZED makes PostgreSQL pick items only once. A plain subquery can run again for each
    /// row, and then takes more than the limit.
    /// </summary>
    public Task<List<OutboxMessage>> ClaimAsync(bool interrupted, int count) => UseAsync((context, table) =>
        context.Set<OutboxMessage>().FromSqlRaw(
            $$"""
            WITH due AS MATERIALIZED (
                SELECT id FROM {{table}} WHERE {{Due}} AND {{(interrupted ? Interrupted : "lease_until IS NULL")}} AND attempts < {3}
                ORDER BY next_attempt_at, id LIMIT {1} FOR UPDATE SKIP LOCKED
            )
            UPDATE {{table}} AS item SET lease_id = gen_random_uuid(), lease_until = clock_timestamp() + {2}, attempts = attempts + 1
            FROM due
            WHERE item.id = due.id RETURNING item.*
            """, recoveryPeriod!, count, options.Lease, options.MaxAttempts).AsNoTracking().ToListAsync());

    public Task<bool> FinishAsync(OutboxMessage message) =>
        EndLeaseAsync(message, "processed_at = clock_timestamp(), error_code = NULL");

    public Task<bool> FailAsync(OutboxMessage message, string errorCode) =>
        EndLeaseAsync(message, "failed_at = clock_timestamp(), error_code = {2}", errorCode);

    public Task<bool> RetryAsync(OutboxMessage message, string errorCode, TimeSpan delay) =>
        EndLeaseAsync(message, "next_attempt_at = clock_timestamp() + {3}, error_code = {2}", errorCode, delay);

    public Task<bool> HoldsLeaseAsync(OutboxMessage message, CancellationToken cancellationToken) => UseAsync(async (context, table) =>
        (await context.Database.SqlQueryRaw<bool>(
            $$"""
            SELECT EXISTS (
                SELECT 1 FROM {{table}} WHERE id = {0} AND lease_id = {1} AND lease_until > clock_timestamp()
            ) AS "Value"
            """, message.Id, message.LeaseId!).ToListAsync(cancellationToken))[0]);

    /// <summary>
    /// How long ago the oldest unfinished item was published, or became due if it was delayed, in seconds. An item that is
    /// not due yet and quarantined items do not count.
    /// </summary>
    public Task<long> OldestWaitingAsync() => UseAsync(async (context, table) =>
        (await context.Database.SqlQueryRaw<long>(
            $$"""
            SELECT coalesce(extract(epoch FROM clock_timestamp() - min(CASE WHEN attempts = 0 THEN greatest(occurred_at, next_attempt_at) ELSE occurred_at END)), 0)::bigint AS "Value"
            FROM {{table}} WHERE processed_at IS NULL AND failed_at IS NULL AND recovery_period = {0}
                AND (attempts > 0 OR next_attempt_at <= clock_timestamp())
            """, recoveryPeriod!).ToListAsync())[0]);

    public Task<int> DeleteOldAsync() => UseAsync((context, table) => context.Database.ExecuteSqlRawAsync(
        $$"""DELETE FROM {{table}} WHERE processed_at < clock_timestamp() - {0}""", options.Retention));

    /// <summary>Returns false if another worker holds the item now, whose result then counts instead.</summary>
    private Task<bool> EndLeaseAsync(OutboxMessage message, string change, params object[] values) => UseAsync(async (context, table) =>
        await context.Database.ExecuteSqlRawAsync(
            $$"""UPDATE {{table}} SET {{change}}, lease_id = NULL, lease_until = NULL WHERE id = {0} AND lease_id = {1}""",
            [message.Id, message.LeaseId!, .. values]) == 1);

    private static string ModuleOf(IServiceScopeFactory scopes, OutboxSource source)
    {
        using var scope = scopes.CreateScope();
        return ((DbContext)scope.ServiceProvider.GetRequiredService(source.ContextType)).OutboxModule();
    }

    private async Task<T> UseAsync<T>(Func<DbContext, string, Task<T>> work)
    {
        await using var scope = scopes.CreateAsyncScope();
        var context = (DbContext)scope.ServiceProvider.GetRequiredService(source.ContextType);
        var table = context.OutboxTable();
        return await work(context, $"{table.GetSchema()}.{table.GetTableName()}");
    }
}
