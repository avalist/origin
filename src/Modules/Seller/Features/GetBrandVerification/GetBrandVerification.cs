using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.GetBrandVerification;

internal sealed record GetBrandVerificationQuery(Guid BrandId) : IQuery<Result<BrandVerificationResponse>>;

/// <summary>
/// <c>ApprovedNumber</c> is the version whose approval counts now, or null. <c>Submissions</c> are all versions,
/// newest first. A draft is not among them, because the owner has not submitted it. <c>Channels</c> are those that
/// were not removed, oldest first.
/// </summary>
internal sealed record BrandVerificationResponse(
    int? ApprovedNumber, OwnerAgreementResponse Agreement, IReadOnlyList<ReviewedSubmissionResponse> Submissions,
    IReadOnlyList<BrandChannelResponse> Channels);

/// <summary>
/// <c>FoundAt</c> and <c>VerifiedBy</c> belong to <c>Verification</c>. <c>Check</c> is the one in progress, or the
/// latest one if that was refused. A channel can have both, because a new check does not end a verification.
/// </summary>
internal sealed record BrandChannelResponse(
    Guid Id, string Type, string Address, ChannelVerificationResponse? Verification, string? FoundAt, Guid? VerifiedBy,
    BrandChannelCheckResponse? Check);

/// <summary>
/// <c>Status</c> is <c>open</c> until the owner asks for the check, then <c>waiting</c>, or <c>refused</c>. The code is
/// left out on purpose: the operator must find it at the address.
/// </summary>
internal sealed record BrandChannelCheckResponse(
    Guid Id, string Status, DateTimeOffset? SubmittedAt, Guid? DecidedBy, DateTimeOffset? DecidedAt, string? RefusalReason);

/// <summary>
/// Whether the current owner accepted the current version of the agreement. An approval needs it, but one that was
/// given earlier continues without it.
/// </summary>
internal sealed record OwnerAgreementResponse(int CurrentVersion, DateTimeOffset? AcceptedAt);

/// <summary>
/// <c>Status</c> is <c>submitted</c>, <c>correction_required</c>, <c>rejected</c> or <c>approved</c>. <c>Version</c> is
/// sent back with the decision. <c>LatestEndsOn</c> is the latest day that an operator can choose as the last one of an
/// approval, and null if the version does not wait for a decision or a required document has expired.
/// </summary>
internal sealed record ReviewedSubmissionResponse(
    Guid Id, int Number, string Status, int Version, SubmissionDetails Details, IReadOnlyList<DocumentResponse> Documents,
    string? NoFoodPermitReason, bool ContentRightsConfirmed, int ChecklistVersion, int AgreementVersion, Guid SubmittedBy,
    DateTimeOffset SubmittedAt, Guid? DecidedBy, DateTimeOffset? DecidedAt, string? DecisionReason,
    SubmissionApprovalResponse? Approval, DateOnly? LatestEndsOn);

/// <summary><c>Status</c> is <c>valid</c>, <c>expired</c>, <c>withdrawn</c> or <c>replaced</c>.</summary>
internal sealed record SubmissionApprovalResponse(
    string Status, DateTimeOffset StartedAt, DateTimeOffset ValidUntil, DateTimeOffset? EndedAt, Guid? EndedBy,
    string? EndReason);

internal sealed class GetBrandVerificationQueryHandler(
    SellerDbContext context, AgreementVersions agreements, TimeProvider time)
    : IQueryHandler<GetBrandVerificationQuery, Result<BrandVerificationResponse>>
{
    public async Task<Result<BrandVerificationResponse>> Handle(
        GetBrandVerificationQuery request, CancellationToken cancellationToken)
    {
        var brandId = request.BrandId;
        if (!await context.Brands.AnyAsync(row => row.Id == brandId, cancellationToken))
            return BrandError.Unknown();

        var now = time.GetUtcNow();
        var submissions = await (
            from submission in context.Submissions.AsNoTracking()
            join acceptance in context.AgreementAcceptances
                on new { submission.BrandId, submission.AcceptanceId }
                equals new { acceptance.BrandId, AcceptanceId = (Guid?)acceptance.Id }
            where submission.BrandId == brandId && submission.Status != SubmissionStatus.Draft
            orderby submission.Number descending
            select new { Row = submission, acceptance.AgreementVersion }).ToListAsync(cancellationToken);
        var approvals = await context.Approvals.AsNoTracking().Where(row => row.BrandId == brandId)
            .ToDictionaryAsync(row => row.SubmissionId, cancellationToken);
        var documents = (await (
                from document in context.SubmissionDocuments.AsNoTracking()
                join file in context.EvidenceFiles.AsNoTracking()
                    on new { document.BrandId, document.FileId } equals new { file.BrandId, FileId = file.Id }
                where document.BrandId == brandId
                orderby file.CreatedAt, file.Id
                select new { Document = document, File = file }).ToListAsync(cancellationToken))
            .ToLookup(row => row.Document.SubmissionId);

        var channels = await context.LoadChannelsAsync(brandId, cancellationToken);

        return new BrandVerificationResponse(
            submissions.Find(item => approvals.GetValueOrDefault(item.Row.Id)?.StatusAt(now) == ApprovalStatus.Valid)?.Row.Number,
            new(agreements.Current.Number,
                await context.FindOwnerAcceptanceAsync(brandId, agreements.Current, cancellationToken)),
            [.. submissions.Select(item =>
            {
                var (row, files) = (item.Row, documents[item.Row.Id].ToList());
                return new ReviewedSubmissionResponse(
                    row.Id, row.Number, row.Status, row.Version, row.Details(),
                    [.. files.Select(file => DocumentResponse.Of(file.Document, file.File))],
                    row.NoFoodPermitReason, row.ContentRightsConfirmed, row.ChecklistVersion, item.AgreementVersion,
                    row.SubmittedBy!.Value, row.SubmittedAt!.Value, row.DecidedBy, row.DecidedAt, row.DecisionReason,
                    approvals.TryGetValue(row.Id, out var approval)
                        ? new(approval.StatusAt(now), approval.StartedAt, approval.ValidUntil, approval.EndedAt,
                            approval.EndedBy, approval.EndReason)
                        : null,
                    row.LatestEndsOn(
                        [.. files.Select(file => new DraftDocument(file.Document, file.File.State == EvidenceFileState.Stored))],
                        now));
            })],
            [.. channels.Select(state => new BrandChannelResponse(
                state.Channel.Id, state.Channel.Type, state.Channel.Address, state.VerificationAt(now),
                state.Verified?.FoundAt, state.Verified?.DecidedBy,
                state.Check is { } check
                    ? new(check.Id, check.Status, check.SubmittedAt, check.DecidedBy, check.DecidedAt, check.RefusalReason)
                    : null))]);
    }
}

internal sealed class GetBrandVerificationEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet(VerificationChanges.AdminPath,
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new GetBrandVerificationQuery(id), cancellationToken))
                        .ToHttpResult(verification => TypedResults.Ok(verification)))
            .RequirePermission(Permissions.VerificationRead)
            .Produces<BrandVerificationResponse>()
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("GetBrandVerification")
            .WithTags("Admin");
}
