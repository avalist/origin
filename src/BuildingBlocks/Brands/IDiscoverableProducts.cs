using Origin.BuildingBlocks.Http;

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

/// <summary>Something that happened to a product that can be listed now.</summary>
/// <param name="Kind">One of <see cref="ProductNewsKind"/>.</param>
/// <param name="Id">The product for a release, and the restock itself for a restock.</param>
/// <param name="OccurredAt">It never changes.</param>
/// <param name="Card">The product as it is now.</param>
public sealed record ProductNews(string Kind, Guid Id, DateTimeOffset OccurredAt, DiscoveredProductCard Card);

public static class ProductNewsKind
{
    /// <summary>The product was published for the first time.</summary>
    public const string Release = "release";

    /// <summary>The product was back in stock. It may be sold out again.</summary>
    public const string Restock = "restock";
}

/// <summary>
/// Which products of all brands can be listed now. The Catalogue module implements it. Ask for every request and never
/// cache the answer. It checks the brand and the stage control too, so the caller needs no other check.
/// </summary>
public interface IDiscoverableProducts
{
    /// <summary>The cards of those products that can be listed now, in no particular order.</summary>
    Task<IReadOnlyList<DiscoveredProductCard>> FindCardsAsync(
        IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken);

    /// <summary>
    /// The latest news of products of these brands that can be listed now, by date and then ID, both descending.
    /// </summary>
    /// <param name="brandIds">Those that may not be shown are left out.</param>
    /// <param name="since">Nothing older.</param>
    /// <param name="before">Only what comes after this position. Null starts with the latest.</param>
    /// <param name="limit">The most to return.</param>
    /// <param name="cancellationToken">Stops the queries.</param>
    Task<IReadOnlyList<ProductNews>> ListNewsAsync(IReadOnlyCollection<Guid> brandIds, DateTimeOffset since,
        PageCursor? before, int limit, CancellationToken cancellationToken);
}
