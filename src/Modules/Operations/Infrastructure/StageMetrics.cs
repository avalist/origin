using System.Diagnostics.Metrics;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Operations.Domain;

namespace Origin.Modules.Operations.Infrastructure;

/// <summary>Counts denied activities. Both labels come from fixed lists.</summary>
internal sealed class StageMetrics(IMeterFactory factory)
{
    public const string MeterName = "Origin.Stages";

    private readonly Counter<long> _denials = factory.Create(MeterName).CreateCounter<long>("origin.stages.denials");

    public void Denied(Activity activity, StageDenial reason) =>
        _denials.Add(1, new("activity", activity.Code), new("reason", reason.Label()));
}

internal static class StageDenialLabels
{
    public static string Label(this StageDenial denial) => denial switch
    {
        StageDenial.SettingsInvalid => "settings_invalid",
        StageDenial.RecoveryHold => "recovery_hold",
        StageDenial.Paused => "paused",
        StageDenial.BrandPaused => "brand_paused",
        StageDenial.NotApproved => "not_approved",
        StageDenial.Expired => "expired",
        StageDenial.Revoked => "revoked",
        StageDenial.OtherEnvironment => "other_environment",
        StageDenial.EarlierPeriod => "earlier_period",
        StageDenial.CheckFailed => "check_failed",
        _ => throw new ArgumentOutOfRangeException(nameof(denial), denial, "Unknown denial.")
    };
}
