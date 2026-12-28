namespace Origin.Modules.Operations.Domain;

/// <summary>What the founder authorized. The system records the statement and cannot verify it.</summary>
internal sealed record FounderAuthorization(string FounderName, DateOnly AuthorizedOn, string EvidenceReference);

internal sealed record StageApproval
{
    public required string Environment { get; init; }
    public required string RecoveryPeriod { get; init; }
    public required string[] Gates { get; init; }
    public required string PolicyVersion { get; init; }
    public required string FounderName { get; init; }
    public required DateOnly AuthorizedOn { get; init; }
    public required string EvidenceReference { get; init; }

    /// <summary>The last day it is valid, or null for no end.</summary>
    public DateOnly? EndsOn { get; init; }

    public required DateTimeOffset ApprovedAt { get; init; }
    public DateTimeOffset? RevokedAt { get; init; }
}

internal sealed record StagePause
{
    public required string Reason { get; init; }
    public string? AlternateChannel { get; init; }
    public required DateTimeOffset PausedAt { get; init; }
}

/// <summary>
/// The current approval and pause of an activity, or of one brand within it. Each change raises the version and
/// returns the history row to save with it.
/// </summary>
internal sealed class StageState
{
    private StageState()
    {
    }

    public Guid Id { get; private init; }
    public string Activity { get; private init; } = null!;

    /// <summary>Null for the whole activity.</summary>
    public Guid? BrandId { get; private init; }

    public StageApproval? Approval { get; private set; }
    public StagePause? Pause { get; private set; }

    /// <summary>Zero means that nothing has been saved.</summary>
    public int Version { get; private set; }

    public bool HasLiveApproval => Approval is { RevokedAt: null };

    public static StageState Create(string activity, Guid? brandId) =>
        new() { Id = Guid.CreateVersion7(), Activity = activity, BrandId = brandId };

    /// <summary>Replaces any earlier approval. A pause stays until it is lifted.</summary>
    public StageHistory Approve(StageApproval approval, Guid operatorId)
    {
        Approval = approval;
        return Next(StageChange.Approved, operatorId, approval.ApprovedAt) with
        {
            Environment = approval.Environment,
            RecoveryPeriod = approval.RecoveryPeriod,
            Gates = approval.Gates,
            PolicyVersion = approval.PolicyVersion,
            EndsOn = approval.EndsOn,
            FounderName = approval.FounderName,
            AuthorizedOn = approval.AuthorizedOn,
            EvidenceReference = approval.EvidenceReference
        };
    }

    public StageHistory PauseWith(StagePause pause, Guid operatorId)
    {
        Pause = pause;
        return Next(StageChange.Paused, operatorId, pause.PausedAt) with
        {
            Reason = pause.Reason,
            AlternateChannel = pause.AlternateChannel
        };
    }

    /// <summary>Only lifts the pause. Whatever approval is left decides what happens next.</summary>
    public StageHistory Reopen(FounderAuthorization authorization, string reason, Guid operatorId, DateTimeOffset now)
    {
        Pause = null;
        return Next(StageChange.Reopened, operatorId, now) with
        {
            Reason = reason,
            FounderName = authorization.FounderName,
            AuthorizedOn = authorization.AuthorizedOn,
            EvidenceReference = authorization.EvidenceReference
        };
    }

    public StageHistory Revoke(string reason, Guid operatorId, DateTimeOffset now)
    {
        Approval = Approval! with { RevokedAt = now };
        return Next(StageChange.Revoked, operatorId, now) with { Reason = reason };
    }

    private StageHistory Next(string change, Guid operatorId, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        Activity = Activity,
        BrandId = BrandId,
        Change = change,
        Version = ++Version,
        OperatorId = operatorId,
        OccurredAt = now
    };
}
