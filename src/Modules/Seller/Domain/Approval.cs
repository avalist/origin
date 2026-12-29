namespace Origin.Modules.Seller.Domain;

/// <summary>
/// Makes one submission the brand's public facts and scope. It counts while it has not been ended and
/// <see cref="ValidUntil"/> is in the future. Expiry is worked out from the time and never stored.
/// </summary>
internal sealed class Approval
{
    public Guid Id { get; init; }
    public Guid BrandId { get; init; }
    public Guid SubmissionId { get; init; }
    public Guid ApprovedBy { get; init; }
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset ValidUntil { get; init; }

    /// <summary>Set when an operator withdraws it or approves a later version.</summary>
    public DateTimeOffset? EndedAt { get; init; }

    public Guid? EndedBy { get; init; }

    /// <summary>Shown to the owner. Empty when a later version replaced this one.</summary>
    public string? EndReason { get; init; }
}
