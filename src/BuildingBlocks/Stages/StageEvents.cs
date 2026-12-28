using Origin.BuildingBlocks.Outbox;

namespace Origin.BuildingBlocks.Stages;

/// <summary>
/// An operator paused an activity. Like every event it holds no reason or brand ID, only whether it concerns one
/// brand.
/// </summary>
public sealed record ActivityPaused(
    Guid AggregateId, int AggregateVersion, string Activity, bool IsForOneBrand, DateTimeOffset ChangedAt) : IIntegrationEvent
{
    public static string EventType => "operations.activity_paused.v1";
}

/// <summary>An operator lifted a pause. The activity still needs an approval that is valid.</summary>
public sealed record ActivityReopened(
    Guid AggregateId, int AggregateVersion, string Activity, bool IsForOneBrand, DateTimeOffset ChangedAt) : IIntegrationEvent
{
    public static string EventType => "operations.activity_reopened.v1";
}
