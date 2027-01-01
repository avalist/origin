using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Features.PublishedStorefront;

namespace Origin.Modules.Content.Features.Shared;

/// <summary>A storefront that anyone may see now.</summary>
/// <param name="Content">The acknowledged version, without the blocks that the brand hides.</param>
internal sealed record ShownStorefront(string Slug, PublicBrandFacts Brand, StorefrontContent Content);

/// <summary>The one check for the shop page, its images and its links out, so that they cannot differ.</summary>
internal sealed class PublicStorefronts(IActivityGate gate, IShopAddresses addresses, IVerifiedBrands brands,
    IRestrictions restrictions, StorefrontReader reader, PublishedImages images) : IPublicStorefronts
{
    public async Task<bool> IsShownAsync(Guid brandId, CancellationToken cancellationToken) =>
        await FindAsync(brandId, cancellationToken) is not null;

    public async Task<IReadOnlyList<PublicStorefrontImage>> ListImagesAsync(
        Guid brandId, CancellationToken cancellationToken) =>
        await FindAsync(brandId, cancellationToken) is { } shown ? ImagesOf(shown.Content) : [];

    public async Task<Result<PublicStorefrontImageContent>> OpenImageAsync(
        Guid brandId, Guid imageId, CancellationToken cancellationToken)
    {
        if (await FindAsync(brandId, cancellationToken) is not { } shown
            || ImagesOf(shown.Content).All(image => image.Id != imageId))
            return ContentError.ImageUnknown();
        var opened = await images.OpenAsync(brandId, shown.Content, imageId, cancellationToken);
        return opened.Map(image => new PublicStorefrontImageContent(image.Content, image.ContentType));
    }

    /// <summary>An image that is used more than once keeps the first description that the brand wrote.</summary>
    private static List<PublicStorefrontImage> ImagesOf(StorefrontContent content)
    {
        var uses = content.Blocks.Where(block => block.IsComplete())
            .SelectMany(block => (block.Images ?? []).Select(image => new PublicStorefrontImage(image.ImageId, image.Alt))
                .Concat(block.ImageId is { } id ? [new PublicStorefrontImage(id, block.ImageAlt ?? "")] : []));
        if (content.Theme.BannerImageId is { } banner)
            uses = uses.Append(new PublicStorefrontImage(banner, ""));
        return [.. uses.DistinctBy(image => image.Id)];
    }

    /// <summary>Null for whatever reason the storefront may not be shown.</summary>
    public async Task<ShownStorefront?> FindAsync(Guid brandId, CancellationToken cancellationToken)
    {
        if ((await gate.CheckAsync(Activity.PublicPublishing, brandId, cancellationToken)).IsFailure
            || await addresses.FindSlugAsync(brandId, cancellationToken) is not { } slug
            || await brands.FindAsync(brandId, cancellationToken) is not { } brand
            || (await restrictions.FindAsync(brandId, cancellationToken)).HidesStorefront)
            return null;

        var read = await reader.ReadAcknowledgedAsync(brandId, cancellationToken);
        return read.TryGetValue(out var storefront) ? new(slug, brand.Facts, storefront.Content.Shown()) : null;
    }
}
