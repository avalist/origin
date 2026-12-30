using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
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

namespace Origin.Modules.Catalogue.Features.SubmitListing;

/// <summary><c>Version</c> is the version of the draft that the person saw.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record ListingSubmission(int Version);

internal sealed record SubmitListingCommand(Guid ProductId, int Version) : ICommand<Result<ListingRevisionResponse>>;

internal sealed class SubmitListingValidator : AbstractValidator<SubmitListingCommand>
{
    public SubmitListingValidator() =>
        RuleFor(row => row.Version).GreaterThan(0)
            .WithErrorCode("product_version_invalid").WithMessage("Send the current version.");
}

internal sealed class SubmitListingHandler(CatalogueDbContext context, ProductAccess access, IVerifiedBrands brands,
    IActorContext actor, RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<SubmitListingCommand, Result<ListingRevisionResponse>>
{
    public async Task<Result<ListingRevisionResponse>> Handle(SubmitListingCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var found = await access.FindEditableAsync(request.ProductId, cancellationToken);
        if (!found.TryGetValue(out var draft))
            return found.Errors[0];
        if (draft.Version != request.Version)
            return Error.Conflict("product_changed", "Reload the draft before submitting it.");
        if (await brands.FindAsync(access.BrandId, cancellationToken) is not { } brand)
            return ProductAccess.Forbidden();

        await access.LoadSectionsAsync(draft, cancellationToken);
        // The lock keeps a term from being retired or renamed between this check and the commit.
        var ids = draft.TermIds().ToArray();
        var terms = await context.Terms.FromSql(
            $"SELECT * FROM catalogue.terms WHERE id = ANY({ids}) ORDER BY id FOR SHARE").ToListAsync(cancellationToken);
        var latest = await access.Revisions(draft.ProductId).MaxAsync(row => (int?)row.Number, cancellationToken);
        var now = time.GetUtcNow();
        var submitted = ListingRevision.Submit(
            draft, terms, brand.Facts.PublicName, (latest ?? 0) + 1, actor.AccountId!.Value, now);
        if (!submitted.TryGetValue(out var revision))
            return Result<ListingRevisionResponse>.Failure(submitted.Errors);

        context.ListingRevisions.Add(revision);
        access.Audit("listing.submitted", new("listing", revision.Id.ToString()));
        context.AppendEvent(new ListingSubmitted(
            revision.Id, revision.Version, revision.BrandId, revision.ProductId, revision.SubmittedAt), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return RevisionRow.From(revision).ToResponse(now, brandIsEligible: true);
    }
}

internal static class SubmitListingEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/{id:guid}/submit",
                async (Guid id, ListingSubmission body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new SubmitListingCommand(id, body.Version), cancellationToken)).ToHttpResult(
                        revision => TypedResults.Created($"/api/v1/brand/products/{id}/revisions/{revision.Id}", revision)))
            .Produces<ListingRevisionResponse>(StatusCodes.Status201Created)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("SubmitListing")
            .WithTags("Brand");
}
