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

namespace Origin.Modules.Catalogue.Features.GetListing;

/// <summary>
/// The version as the brand sees it, and who acted. <c>Version</c> is sent back with an action. <c>PassedAt</c> is the
/// first time that it passed a review. <c>RetiredTerms</c> are the terms of this version that are retired now, with
/// their label at that time. A version that has one cannot pass, but a published one stays published.
/// </summary>
internal sealed record ReviewedRevisionResponse(
    Guid Id, int Number, string Status, int Version, Guid SubmittedBy, DateTimeOffset SubmittedAt, string? ReviewCause,
    string? ReviewReason, Guid? ReviewBy, DateTimeOffset? ReviewAt, Guid? DecidedBy, DateTimeOffset? DecidedAt,
    string? DecisionReason, DateTimeOffset? PassedAt, Guid? UnpublishedBy, DateTimeOffset? UnpublishedAt,
    ListingTermResponse[] RetiredTerms);

/// <summary>
/// <c>BrandName</c> and <c>Title</c> are those of the latest version. <c>BrandIsEligible</c> says whether the brand is
/// approved for the category now. A published product is not shown while it is false. <c>Revisions</c> are all versions,
/// newest first.
/// </summary>
internal sealed record ListingResponse(
    Guid ProductId, Guid BrandId, string BrandName, string Category, string Title, bool BrandIsEligible,
    ReviewedRevisionResponse[] Revisions);

internal sealed record GetListingQuery(Guid BrandId, Guid ProductId) : IQuery<Result<ListingResponse>>;

internal sealed class GetListingHandler(CatalogueDbContext context, IVerifiedBrands brands)
    : IQueryHandler<GetListingQuery, Result<ListingResponse>>
{
    public async Task<Result<ListingResponse>> Handle(GetListingQuery request, CancellationToken cancellationToken)
    {
        var rows = await context.RevisionsOf(request.BrandId, request.ProductId).AsNoTracking()
            .OrderByDescending(row => row.Number)
            .Select(row => new
            {
                row.Id, row.Number, row.Status, row.Version, row.BrandName, row.Category, row.Title, row.SubmittedBy,
                row.SubmittedAt, row.ReviewCause, row.ReviewReason, row.ReviewBy, row.ReviewAt, row.DecidedBy, row.DecidedAt,
                row.DecisionReason, row.PassedAt, row.UnpublishedBy, row.UnpublishedAt
            })
            .ToListAsync(cancellationToken);
        // The same answer for a product that was never published, because operators do not see drafts.
        if (rows.Count == 0)
            return ListingError.Unknown();

        var retired = (await context.TermsOf(request.BrandId, request.ProductId).Where(row => row.Retired)
            .ToListAsync(cancellationToken)).ToLookup(row => row.RevisionId, row => row.Term);
        var latest = rows.First(row => row.Status != RevisionStatus.Replaced);
        var isEligible = await brands.CoversAsync(request.BrandId, latest.Category, cancellationToken);
        return new ListingResponse(
            request.ProductId, request.BrandId, latest.BrandName, latest.Category, latest.Title, isEligible,
            [.. rows.Select(row => new ReviewedRevisionResponse(
                row.Id, row.Number, row.Status, row.Version, row.SubmittedBy, row.SubmittedAt, row.ReviewCause,
                row.ReviewReason, row.ReviewBy, row.ReviewAt, row.DecidedBy, row.DecidedAt, row.DecisionReason, row.PassedAt,
                row.UnpublishedBy, row.UnpublishedAt, [.. retired[row.Id]]))]);
    }
}

internal static class GetListingEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet(ListingReviews.Path,
                async (Guid brandId, Guid productId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new GetListingQuery(brandId, productId), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .RequirePermission(Permissions.ListingRead)
            .Produces<ListingResponse>()
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("GetListing")
            .WithTags("Admin");
}
