using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Features.Shared;

namespace Origin.Modules.Content.Features.PublishedStorefront;

/// <summary>The acknowledged version for an operator, also while the brand or its storefront is hidden.</summary>
internal sealed record GetPublishedStorefrontQuery(Guid BrandId) : IQuery<Result<PublishedStorefrontResponse>>;

/// <param name="Version">The number of the acknowledged version. The draft can be newer.</param>
/// <param name="AcknowledgedAt">When the worker acknowledged it.</param>
/// <param name="PublicName">The approved name, or the registered one while the brand does not count.</param>
/// <param name="Blocks">In the order of the page, without hidden and unfinished ones.</param>
/// <param name="Omitted">Products and channels that a shown block holds and that do not qualify now.</param>
internal sealed record PublishedStorefrontResponse(int Version, DateTimeOffset AcknowledgedAt, string PublicName,
    StorefrontTheme Theme, IReadOnlyList<StorefrontPreviewBlock> Blocks, IReadOnlyList<OmittedReference> Omitted);

internal sealed class GetPublishedStorefrontHandler(
    StorefrontReader reader, IVerifiedBrands brands, IBrandDirectory directory, IPublishedProducts products)
    : IQueryHandler<GetPublishedStorefrontQuery, Result<PublishedStorefrontResponse>>
{
    public async Task<Result<PublishedStorefrontResponse>> Handle(
        GetPublishedStorefrontQuery request, CancellationToken cancellationToken)
    {
        var read = await reader.ReadAcknowledgedAsync(request.BrandId, cancellationToken);
        if (!read.TryGetValue(out var storefront))
            return read.Errors[0];

        var brand = await brands.FindAsync(request.BrandId, cancellationToken);
        var name = brand?.Facts.PublicName
            ?? (await directory.FindNamesAsync([request.BrandId], cancellationToken))[request.BrandId];
        var page = await StorefrontPage.LoadAsync(products, request.BrandId, brand, storefront.Content, cancellationToken);
        return new PublishedStorefrontResponse(storefront.Version, storefront.AcknowledgedAt, name,
            storefront.Content.Theme, page.Blocks, page.Omitted);
    }
}

internal static class GetPublishedStorefrontEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetPublishedStorefrontQuery(id), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<PublishedStorefrontResponse>()
            .ProducesProblems(StatusCodes.Status404NotFound, StatusCodes.Status503ServiceUnavailable)
            .WithName("GetPublishedStorefront")
            .WithTags("Admin");
}
