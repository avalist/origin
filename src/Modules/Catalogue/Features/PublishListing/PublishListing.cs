using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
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

namespace Origin.Modules.Catalogue.Features.PublishListing;

/// <summary><c>Version</c> is the version of the draft that the person saw.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record ListingPublication(int Version);

internal sealed record PublishListingCommand(Guid ProductId, int Version) : ICommand<Result<ListingRevisionResponse>>;

internal sealed class PublishListingValidator : AbstractValidator<PublishListingCommand>
{
    public PublishListingValidator() =>
        RuleFor(row => row.Version).GreaterThan(0)
            .WithErrorCode("product_version_invalid").WithMessage("Send the current version.");
}

internal sealed class PublishListingHandler(CatalogueDbContext context, ProductAccess access, IVerifiedBrands brands,
    IActorContext actor, RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<PublishListingCommand, Result<ListingRevisionResponse>>
{
    public async Task<Result<ListingRevisionResponse>> Handle(PublishListingCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var found = await access.FindEditableAsync(request.ProductId, cancellationToken);
        if (!found.TryGetValue(out var draft))
            return found.Errors[0];
        if (draft.Version != request.Version)
            return Error.Conflict("product_changed", "Reload the draft before publishing it.");
        if (await brands.FindAsync(access.BrandId, cancellationToken) is not { } brand)
            return ProductAccess.Forbidden();

        await access.LoadSectionsAsync(draft, cancellationToken);
        var previous = await context.FindLatestAsync(access.BrandId, draft.ProductId, cancellationToken);
        // The lock keeps a term from being retired or renamed between this check and the commit.
        var ids = draft.TermIds().ToArray();
        var terms = await context.Terms.FromSql(
            $"SELECT * FROM catalogue.terms WHERE id = ANY({ids}) ORDER BY id FOR SHARE").ToListAsync(cancellationToken);
        var last = await access.Revisions(draft.ProductId).MaxAsync(row => (int?)row.Number, cancellationToken);
        var brandHasPassed = await context.ListingRevisions.AnyAsync(
            row => row.BrandId == access.BrandId && row.PassedAt != null, cancellationToken);
        var published = ListingRevision.Publish(draft, terms, brand.Facts.PublicName, (last ?? 0) + 1, previous,
            brandHasPassed, actor.AccountId!.Value, time.GetUtcNow());
        if (!published.TryGetValue(out var revision))
            return Result<ListingRevisionResponse>.Failure(published.Errors);

        // Operators already know about a product that is in review.
        var isNewInReview = revision.Status == RevisionStatus.Review && previous?.Status != RevisionStatus.Review;
        if (previous is not null)
        {
            previous.Replace();
            // Saved first, because only one version of a product can be published or in review.
            await context.SaveChangesAsync(cancellationToken);
        }
        context.ListingRevisions.Add(revision);
        if (revision.Status == RevisionStatus.Published)
            await context.RecordPublicationAsync(revision, revision.SubmittedAt, recovery, time, cancellationToken);
        access.Audit("listing.published", new("listing", revision.Id.ToString()),
            new AuditChanges("status").Add("status", null, revision.Status));
        if (isNewInReview)
        {
            context.AppendEvent(new ListingSubmitted(
                revision.Id, revision.Version, revision.BrandId, revision.ProductId, revision.SubmittedAt), recovery, time);
        }
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ListingRevisionResponse.From(revision);
    }
}

internal static class PublishListingEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/{id:guid}/publish",
                async (Guid id, ListingPublication body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new PublishListingCommand(id, body.Version), cancellationToken)).ToHttpResult(
                        revision => TypedResults.Created($"/api/v1/brand/products/{id}/revisions/{revision.Id}", revision)))
            .Produces<ListingRevisionResponse>(StatusCodes.Status201Created)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("PublishListing")
            .WithTags("Brand");
}
