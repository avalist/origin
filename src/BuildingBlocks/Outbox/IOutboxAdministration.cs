using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Outbox;

/// <summary>
/// Background work that needs an operator, across every module's outbox: items that failed for good, and items
/// quarantined because they belong to another recovery period. The payload is never returned.
/// </summary>
public interface IOutboxAdministration
{
    /// <summary>Newest first. Returns at most <paramref name="count"/> items after the cursor.</summary>
    Task<IReadOnlyList<FailedWorkItem>> ListAsync(PageCursor? after, int count, CancellationToken cancellationToken);

    /// <summary>
    /// Makes an item due again with all its attempts, in the current recovery period, and audits that in the same
    /// transaction. Handlers that already succeeded are still skipped, and activity checks still apply.
    /// </summary>
    Task<Result> ReplayAsync(string module, Guid id, Guid operatorId, string reason, CancellationToken cancellationToken);
}

/// <summary>An item that needs an operator. It failed if <c>FailedAt</c> is set, and is quarantined otherwise.</summary>
public sealed record FailedWorkItem(
    string Module, Guid Id, string Type, DateTimeOffset OccurredAt, DateTimeOffset? FailedAt, int Attempts, string? ErrorCode);
