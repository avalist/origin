using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.RecallListing;

internal sealed record RecallListingCommand(Guid ProductId, Guid RevisionId) : ICommand<Result>;

internal sealed class RecallListingHandler(CatalogueDbContext context, ProductAccess access, IActorContext actor,
    TimeProvider time) : ICommandHandler<RecallListingCommand, Result>
{
    public async Task<Result> Handle(RecallListingCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // The lock on the draft also makes this wait for a decision that is being made.
        var found = await access.FindAsync(request.ProductId, cancellationToken, forUpdate: true);
        if (found.IsFailure)
            return found.Errors[0];
        var revision = await access.Revisions(request.ProductId)
            .SingleOrDefaultAsync(row => row.Id == request.RevisionId, cancellationToken);
        if (revision is null)
            return ListingError.Unknown();
        var recalled = revision.Recall(actor.AccountId!.Value, time.GetUtcNow());
        if (recalled.IsFailure)
            return recalled;

        access.Audit("listing.recalled", new("listing", revision.Id.ToString()));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal static class RecallListingEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/{id:guid}/revisions/{revisionId:guid}/recall",
                async (Guid id, Guid revisionId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new RecallListingCommand(id, revisionId), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("RecallListing")
            .WithTags("Brand");
}
