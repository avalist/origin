using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Brands;

/// <param name="Alt">The description that the brand wrote. Empty for the banner, which has none.</param>
public sealed record PublicStorefrontImage(Guid Id, string Alt);

public sealed record PublicStorefrontImageContent(Stream Content, string ContentType);

/// <summary>
/// Whether anyone can open the storefront of a brand now, and the images that it shows. The Content module implements
/// it. Ask every time and never cache the answer, because an operator can hide the brand or its storefront at any moment.
/// </summary>
public interface IPublicStorefronts
{
    /// <summary>Also false if the brand does not exist, has no shop address or has not published anything.</summary>
    Task<bool> IsShownAsync(Guid brandId, CancellationToken cancellationToken);

    /// <summary>
    /// The images in the blocks and the banner that visitors can see now, each once and never the logo. Empty if the
    /// storefront is not shown. The bytes of an ID never change.
    /// </summary>
    Task<IReadOnlyList<PublicStorefrontImage>> ListImagesAsync(Guid brandId, CancellationToken cancellationToken);

    /// <summary>Fails with <c>image_unknown</c> for every image that <see cref="ListImagesAsync"/> leaves out.</summary>
    Task<Result<PublicStorefrontImageContent>> OpenImageAsync(
        Guid brandId, Guid imageId, CancellationToken cancellationToken);
}
