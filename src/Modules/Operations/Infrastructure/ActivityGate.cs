using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Operations.Domain;
using Origin.Modules.Operations.Infrastructure.Persistence;

namespace Origin.Modules.Operations.Infrastructure;

internal sealed partial class ActivityGate(
    OperationsDbContext context, RecoverySettings recovery, StageMetrics metrics, TimeProvider time,
    ILogger<ActivityGate> logger) : IActivityGate
{
    public async Task<Result> CheckAsync(Activity activity, Guid? brandId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(activity);
        if (brandId is not null && !activity.HasBrandScope)
            throw new ArgumentException($"Activity '{activity.Code}' has no brand scope.", nameof(brandId));

        if (await DenialAsync(activity, brandId, cancellationToken) is not { } denial)
            return Result.Success();

        metrics.Denied(activity, denial);
        return ActivityError.Unavailable();
    }

    public async Task<IReadOnlySet<Guid>> FindAllowedAsync(
        Activity activity, IReadOnlyCollection<Guid> brandIds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(activity);
        ArgumentNullException.ThrowIfNull(brandIds);
        if (!activity.HasBrandScope)
            throw new ArgumentException($"Activity '{activity.Code}' has no brand scope.", nameof(activity));

        try
        {
            var states = await context.StageStates.AsNoTracking()
                .Where(row => row.Activity == activity.Code && (row.BrandId == null || brandIds.Contains(row.BrandId.Value)))
                .ToListAsync(cancellationToken);
            var whole = states.Find(row => row.BrandId is null);
            var brands = states.Where(row => row.BrandId is not null).ToDictionary(row => row.BrandId!.Value);
            var today = StageDecision.Today(time.GetUtcNow());
            // Left out of the metric, because a brand that is not listed is no attempt to do anything.
            return brandIds.Where(id =>
                StageDecision.Evaluate(activity, whole, brands.GetValueOrDefault(id), recovery, today) is null).ToHashSet();
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogCheckFailed(logger, activity.Code, exception.GetType().FullName);
            metrics.Denied(activity, StageDenial.CheckFailed);
            return new HashSet<Guid>();
        }
    }

    private async Task<StageDenial?> DenialAsync(Activity activity, Guid? brandId, CancellationToken cancellationToken)
    {
        try
        {
            var states = await context.StageStates.AsNoTracking()
                .Where(row => row.Activity == activity.Code && (row.BrandId == null || row.BrandId == brandId))
                .ToListAsync(cancellationToken);
            return StageDecision.Evaluate(
                activity,
                states.Find(row => row.BrandId is null),
                states.Find(row => row.BrandId is not null),
                recovery,
                StageDecision.Today(time.GetUtcNow()));
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Any failure denies. The message can hold connection details, so only the type is logged.
            LogCheckFailed(logger, activity.Code, exception.GetType().FullName);
            return StageDenial.CheckFailed;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not check activity {ActivityCode}, so it is denied: {ExceptionType}")]
    private static partial void LogCheckFailed(ILogger logger, string activityCode, string? exceptionType);
}
