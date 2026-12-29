using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;

namespace Origin.Modules.Seller.Features.PreviewPublicFacts;

/// <summary>Goes through the contract that other modules use, so that the preview shows what they will get.</summary>
internal sealed record PreviewPublicFactsQuery(Guid BrandId) : IQuery<Result<PublicPreviewResponse>>;

/// <summary><c>Facts</c> is null while the brand has no valid approval.</summary>
internal sealed record PublicPreviewResponse(PublicBrandFacts? Facts);

internal sealed class PreviewPublicFactsQueryHandler(IVerifiedBrands verified, IBrandDirectory brands)
    : IQueryHandler<PreviewPublicFactsQuery, Result<PublicPreviewResponse>>
{
    public async Task<Result<PublicPreviewResponse>> Handle(
        PreviewPublicFactsQuery request, CancellationToken cancellationToken)
    {
        if (!await brands.ExistsAsync(request.BrandId, cancellationToken))
            return BrandError.Unknown();
        return new PublicPreviewResponse((await verified.FindAsync(request.BrandId, cancellationToken))?.Facts);
    }
}

internal sealed class PreviewPublicFactsEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet($"{VerificationChanges.Path}/public-preview",
                async (IBrandContext caller, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new PreviewPublicFactsQuery(caller.BrandId), cancellationToken))
                        .ToHttpResult(preview => TypedResults.Ok(preview)))
            .RequireBrandOwner()
            .Produces<PublicPreviewResponse>()
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("PreviewOwnPublicFacts")
            .WithTags("Brand");
        endpoints.MapGet($"{BrandResponses.Path}/{{id:guid}}/public-preview",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new PreviewPublicFactsQuery(id), cancellationToken))
                        .ToHttpResult(preview => TypedResults.Ok(preview)))
            .RequirePermission(Permissions.VerificationRead)
            .Produces<PublicPreviewResponse>()
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("PreviewBrandPublicFacts")
            .WithTags("Admin");
    }
}
