using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Brands;

/// <summary>A product as its published version describes it.</summary>
/// <param name="Id">The product. It stays the same when another version is published.</param>
/// <param name="RevisionId">The version that the other facts come from.</param>
/// <param name="PrimaryTaste">The code of the taste, such as <c>bright</c>.</param>
/// <param name="HasCover">Whether <see cref="IPublishedProducts.OpenCoverAsync"/> has an image to open.</param>
public sealed record PublishedProduct(
    Guid Id, Guid RevisionId, string Title, string Category, string PrimaryTaste, bool HasCover);

public sealed record PublishedProductCover(Stream Content, string ContentType);

/// <summary>
/// The products of a brand that are published now, while the brand is approved for their category. A product in review, one
/// that an operator hides, and every product of an inactive brand is not one of them. The Catalogue module implements it.
/// Ask every time and never cache the answer, because this can end at any moment. The caller checks who may ask. It is never permission to show a product in public.
/// </summary>
public interface IPublishedProducts
{
    /// <summary>One page, ordered by title.</summary>
    Task<IReadOnlyList<PublishedProduct>> ListAsync(
        Guid brandId, int offset, int limit, CancellationToken cancellationToken);

    /// <summary>Leaves out unknown products, those of another brand and those that are not published now.</summary>
    Task<IReadOnlyList<PublishedProduct>> FindAsync(
        Guid brandId, IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken);

    /// <summary>
    /// The title of the latest version, also of one that is hidden or no longer published. Null if the brand never
    /// published this product.
    /// </summary>
    Task<string?> FindTitleAsync(Guid brandId, Guid productId, CancellationToken cancellationToken);

    /// <summary>Fails with <c>image_unknown</c> for every product that <see cref="FindAsync"/> leaves out.</summary>
    Task<Result<PublishedProductCover>> OpenCoverAsync(
        Guid brandId, Guid productId, CancellationToken cancellationToken);
}
