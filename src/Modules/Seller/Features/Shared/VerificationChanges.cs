using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.Shared;

/// <summary>What the changes of owners and operators to a verification share.</summary>
internal static class VerificationChanges
{
    public const string Path = "/brand/verification";
    public const string DraftPath = $"{Path}/draft";

    /// <summary>One brand's verification, for operators.</summary>
    public const string AdminPath = $"{BrandResponses.Path}/{{id:guid}}/verification";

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

    /// <summary>The documents of one version, with the state of their files.</summary>
    public static Task<List<DraftDocument>> LoadDocumentsAsync(
        this SellerDbContext context, Submission submission, CancellationToken cancellationToken) => (
        from document in context.SubmissionDocuments
        join file in context.EvidenceFiles
            on new { document.BrandId, document.FileId } equals new { file.BrandId, FileId = file.Id }
        where document.BrandId == submission.BrandId && document.SubmissionId == submission.Id
        select new DraftDocument(document, file.State == EvidenceFileState.Stored)).ToListAsync(cancellationToken);

    /// <summary>
    /// When the brand's current owner accepted this version of the agreement, or null. The acceptance of an earlier
    /// owner does not count.
    /// </summary>
    public static Task<DateTimeOffset?> FindOwnerAcceptanceAsync(
        this SellerDbContext context, Guid brandId, AgreementVersion version, CancellationToken cancellationToken) => (
        from acceptance in context.AgreementAcceptances
        join owner in context.Memberships
            on new { acceptance.BrandId, acceptance.AccountId } equals new { owner.BrandId, owner.AccountId }
        where acceptance.BrandId == brandId && acceptance.AgreementVersion == version.Number
            && owner.Role == BrandRoles.Owner && owner.EndedAt == null
        select (DateTimeOffset?)acceptance.AcceptedAt).SingleOrDefaultAsync(cancellationToken);

    public static void AuditByOwner(
        this SellerDbContext context, string action, AuditTarget target, IBrandContext caller, IActorContext actor,
        TimeProvider time, AuditChanges? changes = null) =>
        context.AuditVerification(action, "brand_user", target, caller.BrandId, actor, time, changes);

    public static void AuditByOperator(
        this SellerDbContext context, string action, AuditTarget target, Guid brandId, IActorContext actor,
        TimeProvider time, AuditChanges? changes = null) =>
        context.AuditVerification(action, "operator", target, brandId, actor, time, changes);

    /// <summary>The record names the brand as its scope and holds nothing that was submitted, and no reason.</summary>
    private static void AuditVerification(
        this SellerDbContext context, string action, string actorType, AuditTarget target, Guid brandId,
        IActorContext actor, TimeProvider time, AuditChanges? changes = null) =>
        context.AppendAudit(
            new AuditEntry(action, new AuditActor(actorType, actor.AccountId!.Value.ToString()), target,
                AuditOutcome.Success)
            {
                Scope = new AuditTarget("brand", brandId.ToString()),
                Changes = changes
            },
            time);

    public static AuditTarget ToAuditTarget(this Submission submission) => new("submission", submission.Id.ToString());

    public static AuditTarget ToAuditTarget(this EvidenceFile file) => new("evidence_file", file.Id.ToString());

    /// <summary>Can have several lines. PostgreSQL cannot store a null character.</summary>
    public static bool IsReason(string? value, int longest) =>
        value is not null && value.Trim().Length >= VerificationLimits.ShortestReason && value.Trim().Length <= longest
        && !value.Any(character => char.IsControl(character) && character is not ('\r' or '\n'));

    /// <summary>A reason that an operator gives and the owner reads.</summary>
    public static void OwnerReason<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(value => IsReason(value, VerificationLimits.Reason))
            .WithErrorCode("reason_invalid")
            .WithMessage($"Give a reason of {VerificationLimits.ShortestReason} to {VerificationLimits.Reason} characters.");
}
