using System.Linq.Expressions;

namespace Origin.Modules.Seller.Domain;

/// <summary>What became of an approval. Worked out when asked, never stored.</summary>
internal static class ApprovalStatus
{
    public const string Valid = "valid";
    public const string Expired = "expired";

    /// <summary>An operator ended it, with a reason.</summary>
    public const string Withdrawn = "withdrawn";

    /// <summary>A later version was approved.</summary>
    public const string Replaced = "replaced";
}

/// <summary>
/// Makes one submission the brand's public facts and scope. It counts while it has not been ended and
/// <see cref="ValidUntil"/> is in the future. Expiry is worked out from the time and never stored.
/// </summary>
internal sealed class Approval
{
    /// <summary>The longest that an approval lasts.</summary>
    public const int Months = 12;

    public Guid Id { get; init; }
    public Guid BrandId { get; init; }
    public Guid SubmissionId { get; init; }
    public Guid ApprovedBy { get; init; }
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset ValidUntil { get; init; }

    /// <summary>Set when an operator withdraws it or approves a later version.</summary>
    public DateTimeOffset? EndedAt { get; private set; }

    public Guid? EndedBy { get; private set; }

    /// <summary>Shown to the owner. Empty when a later version replaced this one.</summary>
    public string? EndReason { get; private set; }

    public static Approval Of(Submission submission, DateTimeOffset validUntil, Guid operatorId, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        BrandId = submission.BrandId,
        SubmissionId = submission.Id,
        ApprovedBy = operatorId,
        StartedAt = now,
        ValidUntil = validUntil
    };

    /// <summary>The approvals that count. A brand has at most one.</summary>
    public static Expression<Func<Approval, bool>> CountsAt(DateTimeOffset now) =>
        row => row.EndedAt == null && row.ValidUntil > now;

    public string StatusAt(DateTimeOffset now) => this switch
    {
        { EndedAt: not null, EndReason: null } => ApprovalStatus.Replaced,
        { EndedAt: not null } => ApprovalStatus.Withdrawn,
        _ => ValidUntil > now ? ApprovalStatus.Valid : ApprovalStatus.Expired
    };

    public void Withdraw(string reason, Guid operatorId, DateTimeOffset now) => End(reason.Trim(), operatorId, now);

    /// <summary>Ends it because a later version was approved.</summary>
    public void Replace(Guid operatorId, DateTimeOffset now) => End(null, operatorId, now);

    private void End(string? reason, Guid operatorId, DateTimeOffset now)
    {
        if (EndedAt is not null)
            throw new InvalidOperationException("The approval has already ended.");

        EndedAt = now;
        EndedBy = operatorId;
        EndReason = reason;
    }
}
