using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.DeleteEvidence;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.RemoveEvidence;

internal sealed record RemoveEvidenceCommand(Guid FileId) : ICommand<Result>;

/// <summary>
/// Takes a file out of the draft. The file itself is deleted unless a submitted version uses it too. Works while
/// onboarding is paused.
/// </summary>
internal sealed class RemoveEvidenceCommandHandler(
    SellerDbContext context, IBrandContext caller, IActorContext actor, RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<RemoveEvidenceCommand, Result>
{
    public async Task<Result> Handle(RemoveEvidenceCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockTeamAsync(caller, cancellationToken))
            return TeamError.NoLongerOwner();

        var file = await context.EvidenceFiles.SingleOrDefaultAsync(
            row => row.BrandId == caller.BrandId && row.Id == request.FileId && row.State != EvidenceFileState.Removed,
            cancellationToken);
        if (file is null)
            return EvidenceError.Unknown();

        var uses = await context.SubmissionDocuments
            .Where(row => row.BrandId == caller.BrandId && row.FileId == file.Id).ToListAsync(cancellationToken);
        var draftId = await context.Submissions
            .Where(row => row.BrandId == caller.BrandId && row.Status == SubmissionStatus.Draft)
            .Select(row => (Guid?)row.Id).SingleOrDefaultAsync(cancellationToken);
        var inDraft = uses.SingleOrDefault(row => row.SubmissionId == draftId);
        if (inDraft is null)
            return EvidenceError.InUse();

        context.Remove(inDraft);
        if (uses.Count == 1)
        {
            file.Remove(time.GetUtcNow());
            context.AppendEvent(new EvidenceRemoved(file.Id), recovery, time);
            context.AuditByOwner(AuditActions.EvidenceRemoved, file.ToAuditTarget(), caller, actor, time);
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class RemoveEvidenceEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapDelete($"{VerificationChanges.DraftPath}/files/{{id:guid}}",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new RemoveEvidenceCommand(id), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound,
                StatusCodes.Status409Conflict)
            .WithName("RemoveEvidence")
            .WithTags("Brand");
}
