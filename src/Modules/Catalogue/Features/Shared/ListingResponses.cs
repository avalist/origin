using System.Linq.Expressions;
using Origin.Modules.Catalogue.Domain;

namespace Origin.Modules.Catalogue.Features.Shared;

/// <summary>The latest version of a product. <c>Reason</c> is what the operator wrote for the brand.</summary>
internal sealed record ListingReviewResponse(Guid Id, int Number, string Status, string? Reason);

/// <summary><c>State</c> is <c>valid</c>, <c>expired</c> or <c>withdrawn</c>. <c>EndReason</c> says why it was withdrawn.</summary>
internal sealed record ListingApprovalResponse(
    string State, DateTimeOffset StartedAt, DateTimeOffset ValidUntil, DateTimeOffset? EndedAt, string? EndReason);

/// <summary>
/// <c>Status</c> is <c>submitted</c>, <c>recalled</c>, <c>correction_required</c>, <c>rejected</c> or <c>approved</c>.
/// </summary>
internal sealed record ListingRevisionResponse(
    Guid Id, int Number, string Status, DateTimeOffset SubmittedAt, DateTimeOffset? RecalledAt, DateTimeOffset? DecidedAt,
    string? Reason, ListingApprovalResponse? Approval);

/// <summary>The parts of a version that its summary needs, so that a history does not load the content.</summary>
internal sealed record RevisionRow(
    Guid Id, int Number, string Status, DateTimeOffset SubmittedAt, DateTimeOffset? RecalledAt, DateTimeOffset? DecidedAt,
    string? Reason, ListingApproval? Approval)
{
    public static Expression<Func<ListingRevision, RevisionRow>> Of { get; } = row => new RevisionRow(
        row.Id, row.Number, row.Status, row.SubmittedAt, row.RecalledAt, row.DecidedAt, row.DecisionReason, row.Approval);

    /// <summary>For a version that is already loaded with its approval.</summary>
    public static RevisionRow From(ListingRevision row) => new(
        row.Id, row.Number, row.Status, row.SubmittedAt, row.RecalledAt, row.DecidedAt, row.DecisionReason, row.Approval);

    public ListingRevisionResponse ToResponse(DateTimeOffset now) => new(
        Id, Number, Status, SubmittedAt, RecalledAt, DecidedAt, Reason, Approval is null ? null
            : new(Approval.StateAt(now), Approval.StartedAt, Approval.ValidUntil, Approval.EndedAt, Approval.EndReason));
}
