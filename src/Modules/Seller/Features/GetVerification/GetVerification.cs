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
/// <c>InProgress</c> is the draft, or the submission that waits for a decision, or null. <c>Checklist</c> is the one
/// it was made with, or the current one.
/// </summary>
internal sealed record VerificationResponse(SubmissionResponse? InProgress, ChecklistResponse Checklist);

/// <summary><c>Status</c> is <c>draft</c> or <c>submitted</c>. <c>Version</c> is sent back with each change.</summary>
internal sealed record SubmissionResponse(
    int Number, string Status, int Version, SubmissionDetails Details, IReadOnlyList<DocumentResponse> Documents,
    string? NoFoodPermitReason, bool ContentRightsConfirmed, DateTimeOffset? SubmittedAt);

/// <summary><c>State</c> is <c>stored</c>, or <c>uploading</c> also for an upload that was cut off.</summary>
internal sealed record DocumentResponse(
    Guid FileId, string Type, string State, string ContentType, int Size, DateOnly? ExpiresOn, bool NeverExpires,
    DateTimeOffset AddedAt);

/// <summary><c>Rule</c> is <c>required</c>, <c>required_or_reason</c> or <c>confirmation</c>.</summary>
internal sealed record ChecklistResponse(int Version, IReadOnlyList<ChecklistItem> Items);

internal sealed class GetVerificationQueryHandler(SellerDbContext context, IBrandContext caller)
    : IQueryHandler<GetVerificationQuery, VerificationResponse>
{
    public async Task<VerificationResponse> Handle(GetVerificationQuery request, CancellationToken cancellationToken)
    {
        var submission = await context.FindInProgressAsync(caller.BrandId, cancellationToken);
        var checklist = submission is null
            ? VerificationChecklist.Current
            : VerificationChecklist.Of(submission.ChecklistVersion);
        return new(
            submission is null ? null : await ToResponseAsync(submission, cancellationToken),
            new(checklist.Version, checklist.Items));
    }

    private async Task<SubmissionResponse> ToResponseAsync(Submission submission, CancellationToken cancellationToken)
    {
        var documents = await (
            from document in context.SubmissionDocuments
            join file in context.EvidenceFiles
                on new { document.BrandId, document.FileId } equals new { file.BrandId, FileId = file.Id }
            where document.BrandId == caller.BrandId && document.SubmissionId == submission.Id
            orderby file.CreatedAt, file.Id
            select new DocumentResponse(
                file.Id, document.Type, file.State, file.ContentType, file.Size, document.ExpiresOn,
                document.NeverExpires, file.CreatedAt)).ToListAsync(cancellationToken);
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
