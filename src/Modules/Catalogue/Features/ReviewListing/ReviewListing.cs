using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.ReviewListing;

/// <summary>
/// Hides a published version until an operator passes it. The brand sees <c>Reason</c>. <c>Version</c> is the one that
/// the operator saw.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record ListingReview(int Version, string Reason);

internal sealed record ReviewListingCommand(Guid BrandId, Guid ProductId, Guid RevisionId, int Version, string Reason)
    : ICommand<Result>;

internal sealed class ReviewListingValidator : AbstractValidator<ReviewListingCommand>
{
    public ReviewListingValidator() => RuleFor(command => command.Reason).BrandReason();
}

/// <summary>Does not ask whether onboarding is allowed, so that a pause never keeps a product up.</summary>
internal sealed class ReviewListingHandler(
    CatalogueDbContext context, IActorContext actor, RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<ReviewListingCommand, Result>
{
    public async Task<Result> Handle(ReviewListingCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var found = await context.LockLatestAsync(
            request.BrandId, request.ProductId, request.RevisionId, cancellationToken);
        if (!found.TryGetValue(out var revision))
            return found.Errors[0];
        var started = revision.StartReview(request.Version, request.Reason, actor.AccountId!.Value, time.GetUtcNow());
        if (started.IsFailure)
            return started;

        context.AuditByOperator("listing.review_started", revision, actor, time);
        context.AppendEvent(
            new ListingDecided(revision.Id, revision.Version, revision.BrandId, revision.ProductId), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal static class ReviewListingEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost(ListingReviews.RevisionPath + "/review",
                async (Guid brandId, Guid productId, Guid revisionId, ListingReview body, ISender sender,
                        CancellationToken cancellationToken) =>
                    (await sender.Send(new ReviewListingCommand(brandId, productId, revisionId, body.Version, body.Reason),
                        cancellationToken)).ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.ListingDecide)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("ReviewListing")
            .WithTags("Admin");
}
