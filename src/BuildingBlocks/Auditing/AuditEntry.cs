namespace Origin.BuildingBlocks.Auditing;

public enum AuditOutcome
{
    Success,
    Failed,
    Denied
}

public sealed record AuditActor(string Type, string Id);

/// <summary>A thing an action applies to, or the scope it happens in.</summary>
public sealed record AuditTarget(string Type, string? Id = null);

/// <summary>What a caller supplies. The record adds its ID, time and trace ID.</summary>
public sealed record AuditEntry(string Action, AuditActor Actor, AuditTarget Target, AuditOutcome Outcome)
{
    public AuditTarget? Scope { get; init; }

    /// <summary>Must not contain secrets.</summary>
    public string? Reason { get; init; }

    public AuditChanges? Changes { get; init; }
}