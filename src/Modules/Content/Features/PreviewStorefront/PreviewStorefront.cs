using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Features.Shared;

namespace Origin.Modules.Content.Features.PreviewStorefront;

/// <summary>What customers would see of the current draft, with the facts that hold now. Nothing here is public.</summary>
internal sealed record PreviewStorefrontQuery : IQuery<Result<StorefrontPreviewResponse>>;

/// <param name="Version">The version of the draft. 0 before the first save.</param>
/// <param name="PublicName">The name that an operator approved.</param>
/// <param name="Blocks">In the order of the page, without hidden and unfinished ones.</param>
/// <param name="Omitted">Products and channels that a shown block holds and that do not qualify now.</param>
internal sealed record StorefrontPreviewResponse(int Version, string PublicName, StorefrontTheme Theme,
    IReadOnlyList<StorefrontPreviewBlock> Blocks, IReadOnlyList<OmittedReference> Omitted);

internal sealed class PreviewStorefrontHandler(
    StorefrontAccess access, StorefrontReader reader, IPublishedProducts products)
    : IQueryHandler<PreviewStorefrontQuery, Result<StorefrontPreviewResponse>>
{
    public async Task<Result<StorefrontPreviewResponse>> Handle(
        PreviewStorefrontQuery request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckAsync(cancellationToken);
        if (!allowed.TryGetValue(out var brand))
            return allowed.Errors[0];
        var read = await reader.ReadDraftAsync(access.BrandId, cancellationToken);
        if (!read.TryGetValue(out var draft))
            return read.Errors[0];

        var page = await StorefrontPage.LoadAsync(products, access.BrandId, brand, draft.Content, cancellationToken);
        return new StorefrontPreviewResponse(
            draft.Version, brand.Facts.PublicName, draft.Content.Theme, page.Blocks, page.Omitted);
    }
}

internal static class PreviewStorefrontEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/draft/preview", async (HttpResponse response, ISender sender, CancellationToken cancellationToken) =>
            {
                response.Headers["X-Robots-Tag"] = "noindex";
                return (await sender.Send(new PreviewStorefrontQuery(), cancellationToken)).ToHttpResult(TypedResults.Ok);
            })
            .Produces<StorefrontPreviewResponse>()
            .ProducesProblems(StatusCodes.Status503ServiceUnavailable)
            .WithName("PreviewStorefrontDraft")
            .WithTags("Brand");
}
