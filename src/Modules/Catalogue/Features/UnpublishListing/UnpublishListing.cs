using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.UnpublishListing;

internal sealed record UnpublishListingCommand(Guid ProductId) : ICommand<Result>;

/// <summary>
/// Asks neither for onboarding nor for the brand's approval, so that a brand can always take its product down. The
/// endpoint group checks the right.
/// </summary>
internal sealed class UnpublishListingHandler(CatalogueDbContext context, ProductAccess access, IActorContext actor,
    TimeProvider time) : ICommandHandler<UnpublishListingCommand, Result>
{
    public async Task<Result> Handle(UnpublishListingCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.LockDraftAsync(access.BrandId, request.ProductId, cancellationToken) is null)
            return ProductAccess.Unknown();
        var latest = await context.FindLatestAsync(access.BrandId, request.ProductId, cancellationToken);
        if (latest is null)
            return ListingError.NotPublished();
        var unpublished = latest.Unpublish(actor.AccountId!.Value, time.GetUtcNow());
        if (unpublished.IsFailure)
            return unpublished;

        access.Audit("listing.unpublished", new("listing", latest.Id.ToString()));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal static class UnpublishListingEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/{id:guid}/unpublish", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new UnpublishListingCommand(id), cancellationToken))
                    .ToHttpResult(() => TypedResults.NoContent()))
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("UnpublishListing")
            .WithTags("Brand");
}
