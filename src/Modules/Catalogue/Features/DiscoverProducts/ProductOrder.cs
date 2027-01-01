namespace Origin.Modules.Catalogue.Features.DiscoverProducts;

/// <summary>What the order of a list needs to know about a product.</summary>
/// <param name="RevisionId">Its published version.</param>
/// <param name="Lowest">The price on the card, in satang. Null if no size is available.</param>
/// <param name="SearchTitle">The normalized title. Empty without a search.</param>
internal sealed record FoundProduct(Guid Id, Guid BrandId, Guid RevisionId, string Category, Guid PrimaryTaste,
    DateTimeOffset? FirstPublishedAt, long? Lowest, string SearchTitle)
{
    public bool Buyable => Lowest is not null;
}

/// <summary>
/// The orders of a product list. All end with the newest product, then the ID, so that pages repeat and skip nothing.
/// Money, membership and what visitors do never change them.
/// </summary>
internal static class ProductOrder
{
    public static IEnumerable<FoundProduct> Newest(IEnumerable<FoundProduct> found) =>
        found.OrderByDescending(row => row.FirstPublishedAt).ThenBy(row => row.Id);

    /// <summary>The lowest first. Products without a price come last.</summary>
    public static IEnumerable<FoundProduct> Price(IEnumerable<FoundProduct> found) =>
        Newest(found).OrderBy(row => row.Lowest ?? long.MaxValue);

    /// <summary>A lower rank is a better match.</summary>
    public static IEnumerable<FoundProduct> BestMatch(IEnumerable<FoundProduct> found, IReadOnlyDictionary<Guid, int> ranks) =>
        Newest(found).OrderBy(row => ranks[row.Id]).ThenByDescending(row => row.Buyable);

    /// <summary>
    /// What can be bought first, then products with a chosen main taste. Among equals, brands take turns: the newest of
    /// each, then the second newest of each.
    /// </summary>
    public static IEnumerable<FoundProduct> Turns(IEnumerable<FoundProduct> found, IReadOnlySet<Guid> tastes) =>
        Newest(found)
            .GroupBy(row => (row.Buyable, Main: tastes.Contains(row.PrimaryTaste), row.BrandId))
            .SelectMany(brand => brand.Select((row, turn) => (Row: row, brand.Key.Main, Turn: turn)))
            .OrderByDescending(item => item.Row.Buyable).ThenByDescending(item => item.Main).ThenBy(item => item.Turn)
            .ThenByDescending(item => item.Row.FirstPublishedAt).ThenBy(item => item.Row.Id)
            .Select(item => item.Row);
}
