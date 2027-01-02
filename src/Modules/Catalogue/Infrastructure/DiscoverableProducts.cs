using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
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

/// <summary>
/// The only place that decides which products of all brands can be listed: those whose product page can be opened and
/// that have a size that is not discontinued. Everything that lists, counts or suggests products of several brands uses
/// it. Ask for every request and never cache the answer.
/// </summary>
internal sealed class DiscoverableProducts(CatalogueDbContext context, IDiscoverableBrands brands, IActivityGate gate)
    : IDiscoverableProducts
{
    /// <summary>Asks which brands may be shown now, and then reads everything else from one moment.</summary>
    /// <param name="cancellationToken">Stops the queries.</param>
    /// <param name="only">Leaves out every other brand. Null is all of them.</param>
    public async Task<Snapshot> ReadAsync(CancellationToken cancellationToken, IReadOnlyCollection<Guid>? only = null)
    {
        var active = await brands.ListAsync(cancellationToken);
        if (only is not null)
            active = [.. active.IntersectBy(only, brand => brand.Id)];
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

    public async Task<IReadOnlyList<DiscoveredProductCard>> FindCardsAsync(
        IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken)
    {
        if (productIds.Count == 0)
            return [];
        var ids = productIds.ToArray();
        await using var snapshot = await ReadAsync(cancellationToken);
        var found = await snapshot.Products(narrow: versions => versions.Where(row => ids.Contains(row.ProductId)))
            .Select(row => new { row.Product.Id, row.Product.FirstPublishedAt })
            .ToListAsync(cancellationToken);
        return await snapshot.FindCardsAsync([.. found.Select(row => (row.Id, row.FirstPublishedAt))], cancellationToken);
    }

    public async Task<IReadOnlyList<ProductNews>> ListNewsAsync(IReadOnlyCollection<Guid> brandIds, DateTimeOffset since,
        PageCursor? before, int limit, CancellationToken cancellationToken)
    {
        if (brandIds.Count == 0)
            return [];
        await using var snapshot = await ReadAsync(cancellationToken, brandIds);
        var shown = snapshot.Brands.Keys.ToArray();
        var versions = snapshot.Versions();
        var releases =
            from version in versions
            join product in context.Products
                on new { version.BrandId, version.ProductId } equals new { product.BrandId, ProductId = product.Id }
            where product.FirstPublishedAt >= since
            select new DatedProduct
            {
                Id = product.Id, OccurredAt = product.FirstPublishedAt!.Value, ProductId = product.Id,
                FirstPublishedAt = product.FirstPublishedAt
            };
        var restocks =
            from restock in context.Restocks
            join product in context.Products
                on new { restock.BrandId, restock.ProductId } equals new { product.BrandId, ProductId = product.Id }
            where shown.Contains(restock.BrandId) && restock.OccurredAt >= since
                && versions.Any(version => version.ProductId == restock.ProductId)
            select new DatedProduct
            {
                Id = restock.Id, OccurredAt = restock.OccurredAt, ProductId = product.Id,
                FirstPublishedAt = product.FirstPublishedAt
            };

        var found = (await LatestAsync(releases)).Select(row => (Kind: ProductNewsKind.Release, Row: row))
            .Concat((await LatestAsync(restocks)).Select(row => (Kind: ProductNewsKind.Restock, Row: row)))
            .OrderByDescending(item => item.Row.OccurredAt).ThenByDescending(item => item.Row.Id).Take(limit).ToList();
        var cards = await snapshot.FindCardsAsync(
            [.. found.Select(item => (item.Row.ProductId, item.Row.FirstPublishedAt))], cancellationToken);
        return [.. found.Zip(cards, (item, card) => new ProductNews(item.Kind, item.Row.Id, item.Row.OccurredAt, card))];

        Task<List<DatedProduct>> LatestAsync(IQueryable<DatedProduct> rows)
        {
            if (before is { } last)
            {
                rows = rows.Where(row => row.OccurredAt < last.OccurredAt
                    || (row.OccurredAt == last.OccurredAt && row.Id.CompareTo(last.Id) < 0));
            }
            return rows.OrderByDescending(row => row.OccurredAt).ThenByDescending(row => row.Id).Take(limit)
                .ToListAsync(cancellationToken);
        }
    }

    private sealed record DatedProduct
    {
        public required Guid Id { get; init; }
        public required DateTimeOffset OccurredAt { get; init; }
        public required Guid ProductId { get; init; }
        public required DateTimeOffset? FirstPublishedAt { get; init; }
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
