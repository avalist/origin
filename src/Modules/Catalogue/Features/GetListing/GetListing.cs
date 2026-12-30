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
/// <c>State</c> is <c>valid</c>, <c>expired</c>, <c>withdrawn</c> or <c>brand_not_eligible</c>. Only a valid one counts.
/// </summary>
internal sealed record ReviewedApprovalResponse(
    string State, DateTimeOffset StartedAt, DateTimeOffset ValidUntil, DateTimeOffset? EndedAt, Guid? EndedBy,
    string? EndReason);

/// <summary>
/// <c>Version</c> is sent back with the decision. <c>RetiredTerms</c> are the terms of this version that are retired now,
/// with their label at submission. A version that has one cannot be approved, but an approval goes on.
/// </summary>
internal sealed record ReviewedRevisionResponse(
    Guid Id, int Number, string Status, int Version, Guid SubmittedBy, DateTimeOffset SubmittedAt, Guid? RecalledBy,
    DateTimeOffset? RecalledAt, Guid? DecidedBy, DateTimeOffset? DecidedAt, string? Reason,
    ReviewedApprovalResponse? Approval, ListingTermResponse[] RetiredTerms);

/// <summary>
/// <c>BrandName</c> and <c>Title</c> are those of the latest version. <c>BrandIsEligible</c> says whether the brand is
/// approved for the category now. <c>LatestEndsOn</c> is the latest day that an operator can choose as the last one of
/// an approval. <c>Revisions</c> are all versions, newest first.
/// </summary>
internal sealed record ListingResponse(
    Guid ProductId, Guid BrandId, string BrandName, string Category, string Title, bool BrandIsEligible,
    DateOnly LatestEndsOn, ReviewedRevisionResponse[] Revisions);

internal sealed record GetListingQuery(Guid BrandId, Guid ProductId) : IQuery<Result<ListingResponse>>;

internal sealed class GetListingHandler(CatalogueDbContext context, IVerifiedBrands brands, TimeProvider time)
    : IQueryHandler<GetListingQuery, Result<ListingResponse>>
{
    public async Task<Result<ListingResponse>> Handle(GetListingQuery request, CancellationToken cancellationToken)
    {
        var rows = await context.RevisionsOf(request.BrandId, request.ProductId).AsNoTracking()
            .OrderByDescending(row => row.Number)
            .Select(row => new
            {
                row.Id, row.Number, row.Status, row.Version, row.BrandName, row.Category, row.Title, row.SubmittedBy,
                row.SubmittedAt, row.RecalledBy, row.RecalledAt, row.DecidedBy, row.DecidedAt, row.DecisionReason, row.Approval
            })
            .ToListAsync(cancellationToken);
        // The same answer for a product that was never submitted, because operators do not see drafts.
        if (rows.Count == 0)
            return ListingError.Unknown();

        var retired = (await context.SubmittedTermsOf(request.BrandId, request.ProductId).Where(row => row.Retired)
            .ToListAsync(cancellationToken)).ToLookup(row => row.RevisionId, row => row.Term);
        var latest = rows[0];
        var isEligible = await brands.CoversAsync(request.BrandId, latest.Category, cancellationToken);
        var now = time.GetUtcNow();
        return new ListingResponse(
            request.ProductId, request.BrandId, latest.BrandName, latest.Category, latest.Title, isEligible,
            ListingApproval.LatestEndsOn(now),
            [.. rows.Select(row => new ReviewedRevisionResponse(
                row.Id, row.Number, row.Status, row.Version, row.SubmittedBy, row.SubmittedAt, row.RecalledBy, row.RecalledAt,
                row.DecidedBy, row.DecidedAt, row.DecisionReason,
                row.Approval is { } approval
                    ? new(approval.StateAt(now, isEligible), approval.StartedAt, approval.ValidUntil, approval.EndedAt,
                        approval.EndedBy, approval.EndReason)
                    : null,
                [.. retired[row.Id]]))]);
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
