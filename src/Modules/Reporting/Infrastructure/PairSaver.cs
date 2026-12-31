using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Reporting.Domain;
using Origin.Modules.Reporting.Features.CloseMonth;
using Origin.Modules.Reporting.Infrastructure.Persistence;

namespace Origin.Modules.Reporting.Infrastructure;

/// <summary>Remembers, until the month closes, that a consumer engaged with a brand.</summary>
internal sealed class PairSaver(IServiceScopeFactory scopes, RecoverySettings recovery, TimeProvider time)
{
    public async Task SaveAsync(DateOnly month, Guid brandId, Guid accountId, CancellationToken cancellationToken)
    {
        // Its own context, so that a failure leaves nothing behind for the next call in the same request.
        await using var scope = scopes.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ReportingDbContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var isNewPair = await context.Database.ExecuteSqlAsync($"""
            INSERT INTO reporting.pairs (month, brand_id, account_id) VALUES ({month}, {brandId}, {accountId})
            ON CONFLICT DO NOTHING
            """, cancellationToken) == 1;
        if (!isNewPair)
            return;

        var isNewMonth = await context.Database.ExecuteSqlAsync(
            $"INSERT INTO reporting.months (month) VALUES ({month}) ON CONFLICT DO NOTHING", cancellationToken) == 1;
        if (isNewMonth)
        {
            context.AppendEvent(
                new MonthDue(Guid.CreateVersion7(), month), recovery, time, EngagementMonth.ClosesAt(month));
            await context.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}
