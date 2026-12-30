using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Brands;

/// <summary>A product as the newest of its versions with a counting approval describes it.</summary>
/// <param name="Id">The product. It stays the same when another version starts to count.</param>
/// <param name="RevisionId">The version that the other facts come from.</param>
/// <param name="PrimaryTaste">The code of the taste, such as <c>bright</c>.</param>
/// <param name="HasCover">Whether <see cref="IApprovedProducts.OpenCoverAsync"/> has an image to open.</param>
public sealed record ApprovedProduct(
    Guid Id, Guid RevisionId, string Title, string Category, string PrimaryTaste, bool HasCover);

public sealed record ApprovedProductCover(Stream Content, string ContentType);

/// <summary>
/// The products of a brand that have a listing approval which counts now. The Catalogue module implements it. Ask
/// every time and never cache the answer, because an approval can end at any moment. The caller checks who may ask.
/// </summary>
public interface IApprovedProducts
{
    /// <summary>One page, ordered by title.</summary>
    Task<IReadOnlyList<ApprovedProduct>> ListAsync(
        Guid brandId, int offset, int limit, CancellationToken cancellationToken);

    /// <summary>Leaves out unknown products, those of another brand and those without a counting approval.</summary>
    Task<IReadOnlyList<ApprovedProduct>> FindAsync(
        Guid brandId, IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken);

    /// <summary>Fails with <c>image_unknown</c> for every product that <see cref="FindAsync"/> leaves out.</summary>
    Task<Result<ApprovedProductCover>> OpenCoverAsync(
        Guid brandId, Guid productId, CancellationToken cancellationToken);
}
