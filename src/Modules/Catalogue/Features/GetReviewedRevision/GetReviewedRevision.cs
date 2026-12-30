using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.GetReviewedRevision;

/// <summary>Who confirmed the right to use an image, and when. This is the only evidence that a version has.</summary>
internal sealed record ImageRightsResponse(Guid ImageId, Guid ConfirmedBy, DateTimeOffset ConfirmedAt);

/// <summary><c>ImageRights</c> has one row for each image, in the order of the version.</summary>
internal sealed record ReviewedContentResponse(ListingContentResponse Content, ImageRightsResponse[] ImageRights);

internal sealed record GetReviewedRevisionQuery(Guid BrandId, Guid ProductId, Guid RevisionId)
    : IQuery<Result<ReviewedContentResponse>>;

internal sealed class GetReviewedRevisionHandler(CatalogueDbContext context, IVerifiedBrands brands, TimeProvider time)
    : IQueryHandler<GetReviewedRevisionQuery, Result<ReviewedContentResponse>>
{
    public async Task<Result<ReviewedContentResponse>> Handle(
        GetReviewedRevisionQuery request, CancellationToken cancellationToken)
    {
        var (brandId, productId, revisionId) = request;
        var category = await context.RevisionsOf(brandId, productId).Where(row => row.Id == revisionId)
            .Select(row => row.Category).SingleOrDefaultAsync(cancellationToken);
        if (category is null)
            return ListingError.Unknown();
        var isEligible = await brands.CoversAsync(brandId, category, cancellationToken);
        var content = await context.FindContentAsync(
            brandId, productId, revisionId, isEligible, time.GetUtcNow(), cancellationToken);
        if (content is null)
            return ListingError.Unknown();
        var rights = await context.SubmittedImagesOf(brandId, productId, revisionId)
            .Select(row => new ImageRightsResponse(row.Id, row.RightsConfirmedBy, row.RightsConfirmedAt))
            .ToArrayAsync(cancellationToken);
        return new ReviewedContentResponse(content, rights);
    }
}

internal static class GetReviewedRevisionEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet(ListingReviews.RevisionPath,
                async (Guid brandId, Guid productId, Guid revisionId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new GetReviewedRevisionQuery(brandId, productId, revisionId), cancellationToken))
                        .ToHttpResult(TypedResults.Ok))
            .RequirePermission(Permissions.ListingRead)
            .Produces<ReviewedContentResponse>()
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("GetReviewedRevision")
            .WithTags("Admin");
}
