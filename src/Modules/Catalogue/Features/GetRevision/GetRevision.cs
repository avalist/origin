using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.GetRevision;

/// <summary><c>Label</c> is the one at submission, also if it was corrected later.</summary>
internal sealed record ListingTermResponse(Guid Id, string Field, string Label);

/// <summary>
/// What was submitted. <c>Terms</c> has every term that it uses, so the tastes and tags are those with that field, and
/// the IDs in the attributes and variants can be looked up there.
/// </summary>
internal sealed record ListingContentResponse(
    ListingRevisionResponse Revision, string BrandName, string Category, string Title, string Description, string? Claims,
    string? Notes, AttributesV1 Attributes, Guid PrimaryTaste, VariantResponse[] Variants, ListingTermResponse[] Terms,
    Guid[] ImageIds, Guid CoverImageId);

internal sealed record GetRevisionQuery(Guid ProductId, Guid RevisionId) : IQuery<Result<ListingContentResponse>>;

internal sealed class GetRevisionHandler(CatalogueDbContext context, ProductAccess access, TimeProvider time)
    : IQueryHandler<GetRevisionQuery, Result<ListingContentResponse>>
{
    public async Task<Result<ListingContentResponse>> Handle(GetRevisionQuery request, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(request.ProductId, cancellationToken);
        if (found.IsFailure)
            return found.Errors[0];
        // The status and approval come from one query. The rest never changes, so it needs no snapshot.
        var revision = await access.Revisions(request.ProductId).AsNoTracking().Where(row => row.Id == request.RevisionId)
            .Include(row => row.Approval).Include(row => row.Variants).Include(row => row.Images)
            .AsSingleQuery().SingleOrDefaultAsync(cancellationToken);
        if (revision is null)
            return ListingError.Unknown();
        var terms = await (from used in context.Set<RevisionTerm>()
                           join term in context.Terms on used.TermId equals term.Id
                           join label in context.Set<TaxonomyTermRevision>()
                               on new { used.TermId, Version = used.TermVersion } equals new { label.TermId, label.Version }
                           where used.BrandId == revision.BrandId && used.ProductId == revision.ProductId
                               && used.RevisionId == revision.Id
                           orderby term.Field, term.Code
                           select new ListingTermResponse(term.Id, term.Field, label.Label))
            .ToArrayAsync(cancellationToken);

        return new ListingContentResponse(
            RevisionRow.From(revision).ToResponse(time.GetUtcNow()), revision.BrandName, revision.Category, revision.Title,
            revision.Description, revision.Claims, revision.Notes, revision.Attributes.Values, revision.PrimaryTaste,
            [.. revision.Variants.OrderBy(row => row.Id).Select(VariantResponse.From)], terms,
            [.. revision.Images.OrderBy(row => row.Position).Select(row => row.ImageId)], revision.CoverImageId);
    }
}

internal static class GetRevisionEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/{id:guid}/revisions/{revisionId:guid}",
                async (Guid id, Guid revisionId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new GetRevisionQuery(id, revisionId), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<ListingContentResponse>()
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("GetListingRevision")
            .WithTags("Brand");
}
