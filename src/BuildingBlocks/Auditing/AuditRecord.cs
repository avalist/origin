using System.Diagnostics;

namespace Origin.BuildingBlocks.Auditing;

/// <summary>
/// One row of the shared audit table. It is internal so that only the Audit module can query it. Other modules
/// append through <see cref="AuditingExtensions"/>.
/// </summary>
internal sealed class AuditRecord
{
    private AuditRecord()
    {
    }

    public Guid Id { get; private init; }
    public DateTimeOffset OccurredAt { get; private init; }
    public string ActorType { get; private init; } = null!;
    public string ActorId { get; private init; } = null!;
    public string Action { get; private init; } = null!;
    public string TargetType { get; private init; } = null!;
    public string? TargetId { get; private init; }
    public string? ScopeType { get; private init; }
    public string? ScopeId { get; private init; }
    public string Outcome { get; private init; } = null!;
    public string? Reason { get; private init; }
    public string? Changes { get; private init; }
    public string TraceId { get; private init; } = null!;

    public static AuditRecord From(AuditEntry entry, DateTimeOffset occurredAt) => new()
    {
        Id = Guid.CreateVersion7(occurredAt),
        OccurredAt = occurredAt,
        ActorType = entry.Actor.Type,
        ActorId = entry.Actor.Id,
        Action = entry.Action,
        TargetType = entry.Target.Type,
        TargetId = entry.Target.Id,
        ScopeType = entry.Scope?.Type,
        ScopeId = entry.Scope?.Id,
        Outcome = entry.Outcome switch
        {
            AuditOutcome.Success => "success",
            AuditOutcome.Failed => "failed",
            AuditOutcome.Denied => "denied",
            _ => throw new ArgumentOutOfRangeException(nameof(entry), entry.Outcome, "Unknown audit outcome.")
        },
        Reason = entry.Reason,
        Changes = entry.Changes?.ToJson(),
        // A command line run has no request activity, so it gets its own ID.
        TraceId = (Activity.Current?.TraceId ?? ActivityTraceId.CreateRandom()).ToHexString()
    };
}