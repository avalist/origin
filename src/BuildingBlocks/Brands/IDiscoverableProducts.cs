namespace Origin.BuildingBlocks.Brands;

/// <summary>A card in a list of several brands, with the price and availability that count now.</summary>
/// <param name="Id">The product.</param>
/// <param name="BrandId">The brand that sells it.</param>
/// <param name="Slug">The address of the shop.</param>
/// <param name="BrandName">The name that an operator approved.</param>
/// <param name="Title">From the published version.</param>
/// <param name="Category">From the published version.</param>
/// <param name="PrimaryTaste">The code of the taste, such as <c>bright</c>.</param>
/// <param name="CoverImageId">Null if the published version has no such image.</param>
/// <param name="Availability"><c>available</c>, <c>coming_soon</c> or <c>sold_out</c>.</param>
/// <param name="LowestPriceThb">The lowest price of an available size. Null if no size is available.</param>
/// <param name="PricesDiffer">Whether another available size costs more.</param>
/// <param name="FirstPublishedAt">It never changes. Null only for a product that an earlier release published.</param>
public sealed record DiscoveredProductCard(Guid Id, Guid BrandId, string Slug, string BrandName, string Title,
    string Category, string PrimaryTaste, Guid? CoverImageId, string Availability, string? LowestPriceThb,
    bool PricesDiffer, DateTimeOffset? FirstPublishedAt);

/// <summary>
/// Which products of all brands can be listed now. The Catalogue module implements it. Ask for every request and never
/// cache the answer. It checks the brand and the stage control too, so the caller needs no other check.
/// </summary>
public interface IDiscoverableProducts
{
    /// <summary>The cards of those products that can be listed now, in no particular order.</summary>
    Task<IReadOnlyList<DiscoveredProductCard>> FindCardsAsync(
        IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken);
}
