using Origin.BuildingBlocks.Stages;

namespace Origin.Modules.Operations.Domain;

/// <summary>Why an activity is denied. Only operators and metrics see it.</summary>
internal enum StageDenial
{
    SettingsInvalid,
    RecoveryHold,
    Paused,
    BrandPaused,
    NotApproved,
    Expired,
    Revoked,
    OtherEnvironment,
    EarlierPeriod,
    CheckFailed
}

/// <summary>The one place that decides whether an activity is allowed.</summary>
internal static class StageDecision
{
    /// <summary>Returns null when the activity is allowed.</summary>
    public static StageDenial? Evaluate(
        Activity activity, StageState? whole, StageState? brand, RecoverySettings recovery, DateOnly today)
    {
        if (recovery.Holds(activity))
            return recovery.Hold == RecoveryHold.Invalid ? StageDenial.SettingsInvalid : StageDenial.RecoveryHold;

        return EvaluateState(whole, brand, recovery, today);
    }

    /// <summary>The same decision without the recovery hold, which the screen shows on its own.</summary>
    public static StageDenial? EvaluateState(
        StageState? whole, StageState? brand, RecoverySettings recovery, DateOnly today)
    {
        if (whole?.Pause is not null)
            return StageDenial.Paused;
        if (brand?.Pause is not null)
            return StageDenial.BrandPaused;

        var forWhole = Evaluate(whole?.Approval, recovery, today);
        if (forWhole is null || brand?.Approval is null)
            return forWhole;

        return Evaluate(brand.Approval, recovery, today);
    }

    /// <summary>Approval dates are calendar dates in Thailand, which has no daylight saving time.</summary>
    public static DateOnly Today(DateTimeOffset now) => DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(7)).DateTime);

    private static StageDenial? Evaluate(StageApproval? approval, RecoverySettings recovery, DateOnly today)
    {
        if (approval is null)
            return StageDenial.NotApproved;
        if (approval.RevokedAt is not null)
            return StageDenial.Revoked;
        if (approval.Environment != recovery.Environment)
            return StageDenial.OtherEnvironment;
        if (approval.RecoveryPeriod != recovery.Period)
            return StageDenial.EarlierPeriod;

        return approval.EndsOn < today ? StageDenial.Expired : null;
    }
}
