using Microsoft.EntityFrameworkCore;
using Npgsql;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Operations.Domain;
using Origin.Modules.Operations.Infrastructure.Persistence;

namespace Origin.Modules.Operations.Infrastructure;

/// <summary>Saves each state change together with its history row and audit record.</summary>
internal sealed class StageStore(OperationsDbContext context, IActorContext actor, TimeProvider time)
{
    public Guid OperatorId => actor.AccountId!.Value;

    /// <summary>The saved state, or a new one with version zero.</summary>
    public async Task<StageState> GetAsync(string activity, Guid? brandId, CancellationToken cancellationToken)
    {
        var state = await context.StageStates.SingleOrDefaultAsync(
            row => row.Activity == activity && row.BrandId == brandId, cancellationToken);
        if (state is null)
        {
            state = StageState.Create(activity, brandId);
            context.Add(state);
        }

        return state;
    }

    public Task<List<StageState>> BrandsAsync(string activity, CancellationToken cancellationToken) =>
        context.StageStates.Where(row => row.Activity == activity && row.BrandId != null).ToListAsync(cancellationToken);

    public void Record(StageHistory change)
    {
        context.Add(change);
        var action = change.Change switch
        {
            StageChange.Approved => AuditActions.StageApproved,
            StageChange.Paused => AuditActions.StagePaused,
            StageChange.Reopened => AuditActions.StageReopened,
            StageChange.Revoked => AuditActions.StageRevoked,
            _ => throw new ArgumentOutOfRangeException(nameof(change), change.Change, "Unknown stage change.")
        };
        context.AppendAudit(
            new AuditEntry(action, new AuditActor("operator", change.OperatorId.ToString()),
                new AuditTarget("activity", change.Activity), AuditOutcome.Success)
            {
                Scope = change.BrandId is { } brandId ? new AuditTarget("brand", brandId.ToString()) : null,
                Reason = change.Reason
            },
            time);
    }

    /// <summary>Returns false, with nothing saved, if someone else changed the same state first.</summary>
    public async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException
            || exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: OperationsDbContext.StateIndex
            })
        {
            context.ChangeTracker.Clear();
            return false;
        }
    }
}
