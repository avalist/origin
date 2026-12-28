namespace Origin.Modules.Operations.Domain;

internal static class StageChange
{
    public const string Approved = "approved";
    public const string Paused = "paused";
    public const string Reopened = "reopened";
    public const string Revoked = "revoked";
}

/// <summary>One change with every value it carried. Rows are only ever added.</summary>
internal sealed record StageHistory
{
    public required Guid Id { get; init; }
    public required string Activity { get; init; }
    public Guid? BrandId { get; init; }
    public required string Change { get; init; }

    /// <summary>The version of the state after this change.</summary>
    public required int Version { get; init; }

    public required Guid OperatorId { get; init; }
    public required DateTimeOffset OccurredAt { get; init; }
    public string? Reason { get; init; }
    public string? AlternateChannel { get; init; }
    public string? Environment { get; init; }
    public string? RecoveryPeriod { get; init; }
    public string[]? Gates { get; init; }
    public string? PolicyVersion { get; init; }
    public DateOnly? EndsOn { get; init; }
    public string? FounderName { get; init; }
    public DateOnly? AuthorizedOn { get; init; }
    public string? EvidenceReference { get; init; }
}
