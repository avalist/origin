using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.SaveSubmissionDocuments;

/// <summary><c>Version</c> is the one the owner saw. Files are added and removed on their own.</summary>
internal sealed record SaveSubmissionDocumentsCommand(int Version, bool ContentRightsConfirmed) : ICommand<Result>;

internal sealed class SaveSubmissionDocumentsCommandHandler(
    SellerDbContext context, IActivityGate activities, IBrandContext caller)
    : ICommandHandler<SaveSubmissionDocumentsCommand, Result>
{
    public async Task<Result> Handle(SaveSubmissionDocumentsCommand request, CancellationToken cancellationToken)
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

        draft.ConfirmContentRights(request.ContentRightsConfirmed);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class SaveSubmissionDocumentsEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut($"{VerificationChanges.DraftPath}/documents",
                async (SaveSubmissionDocumentsCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status409Conflict)
            .WithName("SaveSubmissionDocuments")
            .WithTags("Brand");
}
