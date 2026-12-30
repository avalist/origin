using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Features.Shared;
using Origin.Modules.Content.Infrastructure;
using Origin.Modules.Content.Infrastructure.Cms;

namespace Origin.Modules.Content.Features.PreviewStorefront;

/// <summary>The current draft with the facts that its products and channels have now. Nothing here is public.</summary>
internal sealed record PreviewStorefrontQuery : IQuery<Result<StorefrontPreviewResponse>>;

/// <param name="Version">The version of the draft. 0 before the first save.</param>
/// <param name="PublicName">The name that an operator approved.</param>
/// <param name="Blocks">In the order of the page.</param>
/// <param name="Omitted">Products and channels that the draft holds and that do not qualify now.</param>
internal sealed record StorefrontPreviewResponse(int Version, string PublicName, StorefrontTheme Theme,
    IReadOnlyList<StorefrontPreviewBlock> Blocks, IReadOnlyList<OmittedReference> Omitted);

/// <summary>
/// A block of any type. Fields that its type does not have are null. <c>Products</c> and <c>Channels</c> are empty if
/// none of those in the block qualifies.
/// </summary>
internal sealed record StorefrontPreviewBlock(Guid Id, string Type, string? Heading, string? Text, Guid? ImageId,
    string? ImageAlt, IReadOnlyList<GalleryImage>? Images, IReadOnlyList<ApprovedProduct>? Products,
    IReadOnlyList<PublicBrandChannel>? Channels);

/// <param name="Kind"><c>product</c> or <c>channel</c>.</param>
internal sealed record OmittedReference(Guid BlockId, string Kind, Guid Id);

internal sealed class PreviewStorefrontHandler(
    ContentDbContext context, StorefrontAccess access, CmsClient cms, IApprovedProducts products)
    : IQueryHandler<PreviewStorefrontQuery, Result<StorefrontPreviewResponse>>
{
    public async Task<Result<StorefrontPreviewResponse>> Handle(
        PreviewStorefrontQuery request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckAsync(cancellationToken);
        if (!allowed.TryGetValue(out var brand))
            return allowed.Errors[0];
        var read = await context.ReadDraftAsync(cms, access.BrandId, cancellationToken);
        if (!read.TryGetValue(out var draft))
            return read.Errors[0];

        var qualified = await QualifiedReferences.LoadAsync(
            products, access.BrandId, brand, draft.Content, cancellationToken);
        return new StorefrontPreviewResponse(draft.Version, brand.Facts.PublicName, draft.Content.Theme,
            [.. draft.Content.Blocks.Select(block => new StorefrontPreviewBlock(block.Id, block.Type, block.Heading,
                block.Text, block.ImageId, block.ImageAlt, block.Images,
                Resolve(block.ProductIds, qualified.Products), Resolve(block.ChannelIds, qualified.Channels)))],
            [.. draft.Content.References().Where(reference => !qualified.Contains(reference))
                .Select(reference => new OmittedReference(reference.BlockId, reference.Kind, reference.Id))]);
    }

    private static List<T>? Resolve<T>(Guid[]? ids, IReadOnlyDictionary<Guid, T> qualified) =>
        ids is null ? null : [.. ids.Where(qualified.ContainsKey).Select(id => qualified[id])];
}

internal static class PreviewStorefrontEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/preview", async (HttpResponse response, ISender sender, CancellationToken cancellationToken) =>
            {
                response.Headers["X-Robots-Tag"] = "noindex";
                return (await sender.Send(new PreviewStorefrontQuery(), cancellationToken)).ToHttpResult(TypedResults.Ok);
            })
            .Produces<StorefrontPreviewResponse>()
            .ProducesProblems(StatusCodes.Status503ServiceUnavailable)
            .WithName("PreviewStorefront")
            .WithTags("Brand");
}
