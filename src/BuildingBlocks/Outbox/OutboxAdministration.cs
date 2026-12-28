using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Stages;

namespace Origin.BuildingBlocks.Outbox;

internal sealed class OutboxAdministration(
    IEnumerable<OutboxSource> sources, IServiceProvider services, RecoverySettings recovery, TimeProvider time)
    : IOutboxAdministration
{
    // Everything that no worker will take on its own: see the claim in OutboxStore.
    private readonly Expression<Func<OutboxMessage, bool>> _needsOperator = row =>
        row.FailedAt != null || (row.ProcessedAt == null && row.RecoveryPeriod != recovery.Period);

    public async Task<IReadOnlyList<FailedWorkItem>> ListAsync(PageCursor? after, int count, CancellationToken cancellationToken)
    {
        // Each module can hold the whole page, so take that many from each and keep the newest.
        List<FailedWorkItem> found = [];
        foreach (var context in Contexts())
        {
            var items = context.Set<OutboxMessage>().AsNoTracking().Where(_needsOperator);
            if (after is { } cursor)
            {
                items = items.Where(row => row.OccurredAt < cursor.OccurredAt
                    || (row.OccurredAt == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) < 0));
            }

            var module = context.OutboxModule();
            found.AddRange(await items.OrderByDescending(row => row.OccurredAt).ThenByDescending(row => row.Id).Take(count)
                .Select(row => new FailedWorkItem(
                    module, row.Id, row.Type, row.OccurredAt, row.FailedAt, row.Attempts, row.ErrorCode))
                .ToListAsync(cancellationToken));
        }

        // PostgreSQL compares IDs byte by byte, as their text does. Guid.CompareTo agrees for this layout.
        return [.. found.OrderByDescending(item => item.OccurredAt).ThenByDescending(item => item.Id).Take(count)];
    }

    public async Task<Result> ReplayAsync(
        string module, Guid id, Guid operatorId, string reason, CancellationToken cancellationToken)
    {
        var context = Contexts().FirstOrDefault(item => item.OutboxModule() == module);
        if (context is null || !await context.Set<OutboxMessage>().AnyAsync(row => row.Id == id, cancellationToken))
            return Error.NotFound("not_found", "The item does not exist");
        // Without a period the item would only be quarantined again.
        if (recovery.Period is null)
            return NotReplayable();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // The condition is checked again here, so only one of two replays at the same time succeeds.
        var changed = await context.Set<OutboxMessage>().Where(row => row.Id == id).Where(_needsOperator)
            .ExecuteUpdateAsync(item => item
                .SetProperty(row => row.Attempts, 0)
                .SetProperty(row => row.RecoveryPeriod, recovery.Period)
                .SetProperty(row => row.NextAttemptAt, _ => DateTimeOffset.UtcNow) // The database clock.
                .SetProperty(row => row.FailedAt, (DateTimeOffset?)null)
                .SetProperty(row => row.ErrorCode, (string?)null)
                .SetProperty(row => row.LeaseId, (Guid?)null)
                .SetProperty(row => row.LeaseUntil, (DateTimeOffset?)null), cancellationToken);
        if (changed == 0)
            return NotReplayable();

        context.AppendAudit(
            new AuditEntry(AuditActions.WorkReplayed, new AuditActor("operator", operatorId.ToString()),
                new AuditTarget("outbox_item", id.ToString()), AuditOutcome.Success)
            {
                Scope = new AuditTarget("module", module),
                Reason = reason
            },
            time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }

    private static Error NotReplayable() =>
        Error.Conflict("item_not_replayable", "The item cannot be replayed now. Check the list again");

    private IEnumerable<DbContext> Contexts() =>
        sources.Distinct().Select(source => (DbContext)services.GetService(source.ContextType)!);
}
