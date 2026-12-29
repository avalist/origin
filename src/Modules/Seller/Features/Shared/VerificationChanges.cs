using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.Shared;

/// <summary>What the owner's changes to their verification share.</summary>
internal static class VerificationChanges
{
    public const string Path = "/brand/verification";
    public const string DraftPath = $"{Path}/draft";

    /// <summary>Locks the caller's brand and returns its draft. Fails if there is none that they can change.</summary>
    public static async Task<Result<Submission>> LockDraftAsync(
        this SellerDbContext context, IBrandContext caller, CancellationToken cancellationToken) =>
        await context.LockTeamAsync(caller, cancellationToken)
            ? await context.FindDraftAsync(caller.BrandId, cancellationToken)
            : TeamError.NoLongerOwner();

    /// <summary>The same without a lock, for a check that is repeated later.</summary>
    public static async Task<Result<Submission>> FindDraftAsync(
        this SellerDbContext context, Guid brandId, CancellationToken cancellationToken) =>
        await context.FindInProgressAsync(brandId, cancellationToken) switch
        {
            { Status: SubmissionStatus.Draft } draft => draft,
            null => SubmissionError.Changed(),
            _ => SubmissionError.Waiting()
        };

    /// <summary>The draft, or the submission that waits for a decision.</summary>
    public static Task<Submission?> FindInProgressAsync(
        this SellerDbContext context, Guid brandId, CancellationToken cancellationToken) =>
        context.Submissions.SingleOrDefaultAsync(
            row => row.BrandId == brandId
                && (row.Status == SubmissionStatus.Draft || row.Status == SubmissionStatus.Submitted),
            cancellationToken);

    /// <summary>The record names the brand as its scope and holds nothing that was submitted.</summary>
    public static void AuditByOwner(
        this SellerDbContext context, string action, AuditTarget target, IBrandContext caller, IActorContext actor,
        TimeProvider time) =>
        context.AppendAudit(
            new AuditEntry(action, new AuditActor("brand_user", actor.AccountId!.Value.ToString()), target,
                AuditOutcome.Success)
            {
                Scope = new AuditTarget("brand", caller.BrandId.ToString())
            },
            time);

    public static AuditTarget ToAuditTarget(this EvidenceFile file) => new("evidence_file", file.Id.ToString());
}
