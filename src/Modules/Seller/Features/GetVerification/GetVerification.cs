using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.GetVerification;

internal sealed record GetVerificationQuery : IQuery<VerificationResponse>;

/// <summary>
/// <c>Approval</c> is the newest one, also after it ended. <c>InProgress</c> is the draft, or the submission that waits
/// for a decision, or null. <c>LatestDecision</c> is about the last version that was decided. <c>Checklist</c> is the
/// one that the version in progress was made with, or the current one.
/// </summary>
internal sealed record VerificationResponse(
    OwnerApprovalResponse? Approval, SubmissionResponse? InProgress, DecisionResponse? LatestDecision,
    ChecklistResponse Checklist);

/// <summary>
/// <c>Status</c> is <c>valid</c>, <c>expired</c> or <c>withdrawn</c>, and only <c>valid</c> counts as approved.
/// <c>EndReason</c> says why it was withdrawn. The scope is that of the approved version.
/// </summary>
internal sealed record OwnerApprovalResponse(
    int Number, string Status, IReadOnlyList<string> Categories, IReadOnlyList<string> Roles, DateTimeOffset StartedAt,
    DateTimeOffset ValidUntil, DateTimeOffset? EndedAt, string? EndReason);

/// <summary><c>Status</c> is <c>approved</c>, <c>correction_required</c> or <c>rejected</c>.</summary>
internal sealed record DecisionResponse(int Number, string Status, string? Reason, DateTimeOffset DecidedAt);

/// <summary><c>Status</c> is <c>draft</c> or <c>submitted</c>. <c>Version</c> is sent back with each change.</summary>
internal sealed record SubmissionResponse(
    int Number, string Status, int Version, SubmissionDetails Details, IReadOnlyList<DocumentResponse> Documents,
    string? NoFoodPermitReason, bool ContentRightsConfirmed, DateTimeOffset? SubmittedAt);

/// <summary><c>Rule</c> is <c>required</c>, <c>required_or_reason</c> or <c>confirmation</c>.</summary>
internal sealed record ChecklistResponse(int Version, IReadOnlyList<ChecklistItem> Items);

internal sealed class GetVerificationQueryHandler(SellerDbContext context, IBrandContext caller, TimeProvider time)
    : IQueryHandler<GetVerificationQuery, VerificationResponse>
{
    public async Task<VerificationResponse> Handle(GetVerificationQuery request, CancellationToken cancellationToken)
    {
        var submission = await context.FindInProgressAsync(caller.BrandId, cancellationToken);
        var checklist = submission is null
            ? VerificationChecklist.Current
            : VerificationChecklist.Of(submission.ChecklistVersion);
        return new(
            await FindApprovalAsync(cancellationToken),
            submission is null ? null : await ToResponseAsync(submission, cancellationToken),
            await context.Submissions.Where(row => row.BrandId == caller.BrandId && row.DecidedAt != null)
                .OrderByDescending(row => row.Number)
                .Select(row => new DecisionResponse(row.Number, row.Status, row.DecisionReason, row.DecidedAt!.Value))
                .FirstOrDefaultAsync(cancellationToken),
            new(checklist.Version, checklist.Items));
    }

    private async Task<OwnerApprovalResponse?> FindApprovalAsync(CancellationToken cancellationToken)
    {
        // Each approval is of a later version than the one before it.
        var found = await (
            from approval in context.Approvals.AsNoTracking()
            join submission in context.Submissions.AsNoTracking()
                on new { approval.BrandId, approval.SubmissionId } equals new { submission.BrandId, SubmissionId = submission.Id }
            where approval.BrandId == caller.BrandId
            orderby submission.Number descending
            select new { approval, submission }).FirstOrDefaultAsync(cancellationToken);
        return found is null
            ? null
            : new(found.submission.Number, found.approval.StatusAt(time.GetUtcNow()), found.submission.Categories,
                found.submission.Roles, found.approval.StartedAt, found.approval.ValidUntil, found.approval.EndedAt,
                found.approval.EndReason);
    }

    private async Task<SubmissionResponse> ToResponseAsync(Submission submission, CancellationToken cancellationToken)
    {
        var documents = await (
            from document in context.SubmissionDocuments
            join file in context.EvidenceFiles
                on new { document.BrandId, document.FileId } equals new { file.BrandId, FileId = file.Id }
            where document.BrandId == caller.BrandId && document.SubmissionId == submission.Id
            orderby file.CreatedAt, file.Id
            select DocumentResponse.Of(document, file)).ToListAsync(cancellationToken);
        return new(
            submission.Number, submission.Status, submission.Version, submission.Details(), documents,
            submission.NoFoodPermitReason, submission.ContentRightsConfirmed, submission.SubmittedAt);
    }
}

internal sealed class GetVerificationEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet(VerificationChanges.Path,
                async (ISender sender, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await sender.Send(new GetVerificationQuery(), cancellationToken)))
            .RequireBrandOwner()
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("GetVerification")
            .WithTags("Brand");
}
