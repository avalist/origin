using Origin.BuildingBlocks.Brands;
using Origin.Modules.Content.Domain;

namespace Origin.Modules.Content.Features.Shared;

/// <summary>
/// A block of any type. Fields that its type does not have are null. <c>Products</c> and <c>Channels</c> are empty if
/// none of those in the block qualifies.
/// </summary>
internal sealed record StorefrontPreviewBlock(Guid Id, string Type, string? Heading, string? Text, Guid? ImageId,
    string? ImageAlt, IReadOnlyList<GalleryImage>? Images, IReadOnlyList<PublishedProduct>? Products,
    IReadOnlyList<PublicBrandChannel>? Channels);

/// <param name="Kind"><c>product</c> or <c>channel</c>.</param>
internal sealed record OmittedReference(Guid BlockId, string Kind, Guid Id);

/// <summary>The parts of some content that customers would see, with the facts that hold now.</summary>
/// <param name="Blocks">In the order of the page, without hidden and unfinished ones.</param>
/// <param name="Omitted">Products and channels that a shown block holds and that do not qualify now.</param>
internal sealed record StorefrontPage(
    IReadOnlyList<StorefrontPreviewBlock> Blocks, IReadOnlyList<OmittedReference> Omitted)
{
    /// <param name="products">Says which products qualify.</param>
    /// <param name="brandId">The brand that owns the content.</param>
    /// <param name="brand">Null if the brand does not count now. Then no product and no channel qualifies.</param>
    /// <param name="content">All of it, also what the brand hides.</param>
    /// <param name="cancellationToken">Stops the reads.</param>
    public static async Task<StorefrontPage> LoadAsync(IPublishedProducts products, Guid brandId, VerifiedBrand? brand,
        StorefrontContent content, CancellationToken cancellationToken)
    {
        var shown = content.Shown();
        var qualified = await QualifiedReferences.LoadAsync(products, brandId, brand, shown, cancellationToken);
        return new(
            [.. shown.Blocks.Where(block => block.IsComplete()).Select(block => new StorefrontPreviewBlock(block.Id,
                block.Type, block.Heading, block.Text, block.ImageId, block.ImageAlt, block.Images,
                Resolve(block.ProductIds, qualified.Products), Resolve(block.ChannelIds, qualified.Channels)))],
            [.. shown.References().Where(reference => !qualified.Contains(reference))
                .Select(reference => new OmittedReference(reference.BlockId, reference.Kind, reference.Id))]);
    }

    /// <summary>In the order of the block. Null if its type does not have such a list.</summary>
    public static List<T>? Resolve<T>(Guid[]? ids, IReadOnlyDictionary<Guid, T> qualified) =>
        ids is null ? null : [.. ids.Where(qualified.ContainsKey).Select(id => qualified[id])];
}
