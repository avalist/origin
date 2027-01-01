using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Catalogue.Domain;

namespace Origin.Modules.Catalogue.Infrastructure;

/// <summary>A product that can be listed now: its published version, and the product that keeps its first date.</summary>
internal sealed record DiscoverableProduct
{
    public required ListingRevision Revision { get; init; }
    public required Product Product { get; init; }

    /// <summary>The price of <see cref="CardOffer"/>, in satang. Null if no size is available.</summary>
    public required long? Lowest { get; init; }
}

/// <summary>A card in a list of several brands, with the price and availability that count now.</summary>
/// <param name="Id">The product.</param>
/// <param name="Slug">The address of the shop.</param>
/// <param name="PrimaryTaste">The code of the taste, such as <c>bright</c>.</param>
/// <param name="CoverImageId">Null if the published version has no such image.</param>
/// <param name="Availability"><c>available</c>, <c>coming_soon</c> or <c>sold_out</c>.</param>
/// <param name="LowestPriceThb">The lowest price of an available size. Null if no size is available.</param>
/// <param name="PricesDiffer">Whether another available size costs more.</param>
/// <param name="FirstPublishedAt">It never changes. Null only for a product that an earlier release published.</param>
internal sealed record DiscoveredProductCard(Guid Id, Guid BrandId, string Slug, string BrandName, string Title,
    string Category, string PrimaryTaste, Guid? CoverImageId, string Availability, string? LowestPriceThb,
    bool PricesDiffer, DateTimeOffset? FirstPublishedAt);

/// <summary>
/// The only place that decides which products of all brands can be listed: those whose product page can be opened and
/// that have a size that is not discontinued. Everything that lists, counts or suggests products of several brands uses
/// it. Ask for every request and never cache the answer.
/// </summary>
internal sealed class DiscoverableProducts(CatalogueDbContext context, IDiscoverableBrands brands, IActivityGate gate)
{
    /// <summary>Asks which brands may be shown now, and then reads everything else from one moment.</summary>
    public async Task<Snapshot> ReadAsync(CancellationToken cancellationToken)
    {
        var active = await brands.ListAsync(cancellationToken);
        var allowed = await gate.FindAllowedAsync(
            Activity.PublicPublishing, [.. active.Select(brand => brand.Id)], cancellationToken);
        var shown = active.Where(brand => allowed.Contains(brand.Id)).ToDictionary(brand => brand.Id);

        var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        try
        {
            await context.Database.ExecuteSqlAsync($"SET TRANSACTION READ ONLY", cancellationToken);
            return new Snapshot(context, transaction, shown);
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    /// <summary>The products of one request. Its queries agree with each other. Dispose it after the last one.</summary>
    internal sealed class Snapshot(CatalogueDbContext context, IDbContextTransaction transaction,
        IReadOnlyDictionary<Guid, DiscoverableBrand> brands) : IAsyncDisposable
    {
        /// <summary>The brands that can be shown now, by ID.</summary>
        public IReadOnlyDictionary<Guid, DiscoverableBrand> Brands => brands;

        /// <summary>
        /// The published version of every product that can be listed, in no particular order.
        /// <para>PostgreSQL takes the columns of a key for independent. If several of them are compared, it expects one row
        /// instead of thousands, and a query then takes seconds. So name the category here instead of filtering by it, compare
        /// versions by their own ID alone, and add the product only where its date is needed.</para>
        /// </summary>
        /// <param name="category">Null is all of them.</param>
        public IQueryable<ListingRevision> Versions(string? category = null) =>
            Published(category).Where(version => context.Set<RevisionVariant>().Any(size => size.RevisionId == version.Id
                && (size.Offer == null ? size.Availability : size.Offer.Availability) != "discontinued"));

        /// <summary>
        /// The same products as <see cref="Versions"/>, with their dates and prices. It reads the sizes once for both the
        /// rule and the price.
        /// </summary>
        /// <param name="narrow">Leaves out versions, and adds none.</param>
        public IQueryable<DiscoverableProduct> Products(
            string? category = null, Func<IQueryable<ListingRevision>, IQueryable<ListingRevision>>? narrow = null)
        {
            var offers = context.Set<RevisionVariant>()
                .Select(size => new
                {
                    size.RevisionId,
                    Satang = size.Offer == null ? size.Satang : size.Offer.Satang,
                    Availability = size.Offer == null ? size.Availability : size.Offer.Availability
                })
                .Where(size => size.Availability != "discontinued")
                .GroupBy(size => size.RevisionId)
                .Select(sizes => new
                {
                    RevisionId = sizes.Key,
                    Lowest = sizes.Min(size => size.Availability == "available" ? (long?)size.Satang : null)
                });
            var versions = Published(category);
            return
                from revision in narrow is null ? versions : narrow(versions)
                join product in context.Products.AsNoTracking()
                    on new { revision.BrandId, revision.ProductId } equals new { product.BrandId, ProductId = product.Id }
                join offer in offers on revision.Id equals offer.RevisionId
                select new DiscoverableProduct { Revision = revision, Product = product, Lowest = offer.Lowest };
        }

        /// <summary>
        /// The cards of products that were read from here before, in the same order. It does not check them again, because
        /// nothing changes within a snapshot.
        /// </summary>
        public async Task<IReadOnlyList<DiscoveredProductCard>> FindCardsAsync(
            IReadOnlyList<(Guid Id, DateTimeOffset? FirstPublishedAt)> found, CancellationToken cancellationToken)
        {
            if (found.Count == 0)
                return [];
            var ids = found.Select(row => row.Id).ToArray();
            var cards = (await context.FindCardsAsync(
                    context.ListingRevisions.AsNoTracking()
                        .Where(row => row.Status == RevisionStatus.Published && ids.Contains(row.ProductId)),
                    cancellationToken))
                .ToDictionary(row => row.Card.Id);
            return
            [
                .. from row in found
                let card = cards[row.Id].Card
                let brand = brands[cards[row.Id].BrandId]
                select new DiscoveredProductCard(card.Id, brand.Id, brand.Slug, brand.PublicName, card.Title, card.Category,
                    card.PrimaryTaste, card.CoverImageId, card.Availability, card.LowestPriceThb, card.PricesDiffer,
                    row.FirstPublishedAt)
            ];
        }

        /// <summary>Also products whose sizes are all discontinued. They cannot be listed, so this stays in here.</summary>
        private IQueryable<ListingRevision> Published(string? category) =>
            context.PublishedIn(
                brands.Values.SelectMany(brand => brand.Categories
                    .Where(approved => category is null || approved == category).Select(approved => (brand.Id, approved))),
                brands.Values.SelectMany(brand => brand.HiddenProducts));

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
