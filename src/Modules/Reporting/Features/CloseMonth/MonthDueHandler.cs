using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Reporting.Domain;
using Origin.Modules.Reporting.Infrastructure.Persistence;

namespace Origin.Modules.Reporting.Features.CloseMonth;

/// <summary>Raised with the first pair of a month, and delivered when that month must close.</summary>
/// <param name="AggregateId">A new ID, because a month has none.</param>
/// <param name="Month">The first day of the month.</param>
internal sealed record MonthDue(Guid AggregateId, DateOnly Month) : IIntegrationEvent
{
    public static string EventType => "reporting.month_due.v1";

    public int AggregateVersion => 1;
}

/// <summary>
/// Keeps the number of pairs per brand and deletes the pairs. It does not ask the stage control, because it only
/// reduces personal data.
/// </summary>
internal sealed class MonthDueHandler(ReportingDbContext context, RecoverySettings recovery, TimeProvider time)
    : IEventHandler<MonthDue>
{
    /// <summary>
    /// One statement, so all of it happens or nothing. It is saved before the receipt, which is safe because
    /// repeating it finds the month closed and does nothing.
    /// </summary>
    public async Task HandleAsync(MonthDue integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        // An operator's replay delivers at once. Closing now would lose later pairs, so wait again. The new event is
        // saved together with the receipt.
        var now = time.GetUtcNow();
        var closesAt = EngagementMonth.ClosesAt(integrationEvent.Month);
        if (now < closesAt)
        {
            context.AppendEvent(integrationEvent, recovery, time, closesAt);
            return;
        }

        await context.Database.ExecuteSqlAsync($"""
            WITH closed AS (
                UPDATE reporting.months SET closed_at = {now}
                WHERE month = {integrationEvent.Month} AND closed_at IS NULL
                RETURNING month
            ), deleted AS (
                DELETE FROM reporting.pairs USING closed WHERE pairs.month = closed.month
                RETURNING pairs.month, pairs.brand_id
            )
            INSERT INTO reporting.final_months (month, brand_id, pairs)
            SELECT month, brand_id, count(*) FROM deleted GROUP BY month, brand_id
            """, cancellationToken);
    }
}
