using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.SubmitVerification;

/// <summary><c>Version</c> is the one the owner saw.</summary>
internal sealed record SubmitVerificationCommand(int Version) : ICommand<Result>;

internal sealed class SubmitVerificationCommandHandler(
    SellerDbContext context, AgreementVersions agreements, IActivityGate activities, IBrandContext caller,
    IActorContext actor, TimeProvider time)
    : ICommandHandler<SubmitVerificationCommand, Result>
{
    public async Task<Result> Handle(SubmitVerificationCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var found = await context.LockDraftAsync(caller, cancellationToken);
        if (!found.TryGetValue(out var draft))
            return found.Errors[0];
        if (draft.Version != request.Version)
            return SubmissionError.Changed();

        // The acceptance of an earlier owner or of an earlier version does not count.
        var accountId = actor.AccountId!.Value;
        var acceptanceId = await context.AgreementAcceptances
            .Where(row => row.BrandId == caller.BrandId && row.AccountId == accountId
                && row.AgreementVersion == agreements.Current.Number)
            .Select(row => (Guid?)row.Id).SingleOrDefaultAsync(cancellationToken);
        if (acceptanceId is null)
            return SubmissionError.AgreementRequired();

        var documents = await (
            from document in context.SubmissionDocuments
            join file in context.EvidenceFiles
                on new { document.BrandId, document.FileId } equals new { file.BrandId, FileId = file.Id }
            where document.BrandId == caller.BrandId && document.SubmissionId == draft.Id
            select new DraftDocument(document, file.State == EvidenceFileState.Stored)).ToListAsync(cancellationToken);
        var submitted = draft.Submit(documents, acceptanceId.Value, accountId, time.GetUtcNow());
        if (submitted.IsFailure)
            return submitted;

        context.AuditByOwner(
            AuditActions.VerificationSubmitted, new AuditTarget("submission", draft.Id.ToString()), caller, actor, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class SubmitVerificationEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{VerificationChanges.DraftPath}/submit",
                async (SubmitVerificationCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status409Conflict)
            .WithName("SubmitVerification")
            .WithTags("Brand");
}
