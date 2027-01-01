using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.DiscoverProducts;

/// <summary>
/// The filters of a product list, and how many products each option would give. Filters are this fixed list, and values
/// that nobody knows match nothing. The address of a hidden shop is such a value, so it looks the same.
/// </summary>
internal sealed class ProductSelection
{
    private const string Category = "category";
    private const string Brand = "brand";
    private const string Taste = "taste";
    private const string Format = "format";

    private static readonly StringComparer ByName = StringComparer.Create(CultureInfo.GetCultureInfo("th-TH"), ignoreCase: true);

    /// <summary>Those that depend on the category, in the order in which they are offered.</summary>
    private static readonly (string Field, string Parameter)[] CategoryFields =
    [
        ("tag", "tag"), ("origin", "origin"), ("cacao_origin", "cacaoOrigin"), ("process", "process"), ("roast", "roast"),
        ("type", "type"), ("processing", "processing"), ("intended_use", "intendedUse"), (Format, Format)
    ];

    private readonly CatalogueDbContext _context;
    private readonly IQueryable<DiscoverableProduct> _products;
    private readonly IReadOnlyDictionary<Guid, (string Slug, string Name)> _brands;
    private readonly IReadOnlyList<TaxonomyTerm> _terms;
    private readonly string? _category;
    private readonly Dictionary<string, string[]> _chosen;
    private readonly bool _available;
    private readonly long? _from;
    private readonly long? _to;

    private ProductSelection(CatalogueDbContext context, IQueryable<DiscoverableProduct> products,
        IReadOnlyDictionary<Guid, (string Slug, string Name)> brands, IReadOnlyList<TaxonomyTerm> terms,
        DiscoverProductsQuery request)
    {
        (_context, _products, _brands, _terms) = (context, products, brands, terms);
        _category = string.IsNullOrEmpty(request.Category) ? null : request.Category;
        _available = request.Available == true;
        _from = DiscoverProductsQuery.ToBaht(request.MinPrice) * 100L;
        _to = DiscoverProductsQuery.ToBaht(request.MaxPrice) * 100L;
        _chosen = new (string Field, string[]? Values)[]
            {
                (Brand, request.Brand), (Taste, request.Taste), ("tag", request.Tag), ("origin", request.Origin),
                ("process", request.Process), ("roast", request.Roast), ("type", request.Type),
                ("processing", request.Processing), ("intended_use", request.IntendedUse),
                ("cacao_origin", request.CacaoOrigin), (Format, request.Format)
            }
            .Select(filter => (filter.Field, Values: (filter.Values ?? []).Where(value => value.Length > 0).Distinct().ToArray()))
            .Where(filter => filter.Values.Length > 0)
            .ToDictionary(filter => filter.Field, filter => filter.Values);
        ChosenTastes = _chosen.ContainsKey(Taste) ? TermsOf(Taste, _category).ToHashSet() : [];
        Chosen = Select(_category);
    }

    /// <summary>The products that match everything.</summary>
    public IQueryable<DiscoverableProduct> Chosen { get; }

    public IReadOnlySet<Guid> ChosenTastes { get; }

    private bool HasPrice => _from is not null || _to is not null;

    public static async Task<ProductSelection> ReadAsync(CatalogueDbContext context, DiscoverableProducts.Snapshot snapshot,
        ProductSearch? search, DiscoverProductsQuery request, CancellationToken cancellationToken) =>
        new(context, search?.Match(snapshot.Products) ?? snapshot.Products,
            snapshot.Brands.ToDictionary(brand => brand.Key, brand => (brand.Value.Slug, brand.Value.PublicName)),
            await context.Terms.AsNoTracking().ToListAsync(cancellationToken), request);

    /// <summary>Everything that matches, because brands can take turns only in the whole list.</summary>
    public async Task<IReadOnlyList<FoundProduct>> FindAsync(CancellationToken cancellationToken) =>
        await Chosen.Select(row => new FoundProduct(row.Product.Id, row.Product.BrandId, row.Revision.Category,
                row.Revision.PrimaryTaste, row.Product.FirstPublishedAt,
                // The price of CardOffer.
                row.Revision.Variants
                    .Where(size => (size.Offer == null ? size.Availability : size.Offer.Availability) == "available")
                    .Min(size => (long?)(size.Offer == null ? size.Satang : size.Offer.Satang)),
                EF.Property<string>(row.Revision, ListingMapping.SearchTitle)))
            .ToListAsync(cancellationToken);

    /// <param name="found">The products of <see cref="Chosen"/>.</param>
    public async Task<IReadOnlyList<ProductFilter>> ListFiltersAsync(
        IReadOnlyCollection<FoundProduct> found, CancellationToken cancellationToken)
    {
        // Filters without a choice count the same products, so one query is enough for all of them.
        var terms = await CountTermsAsync(Chosen, cancellationToken);
        List<ProductFilter> filters =
        [
            new(Category, Options(await CountCategoriesAsync(found, cancellationToken), _category is null ? [] : [_category],
                code => TaxonomySchema.CategoryLabels.GetValueOrDefault(code))),
            await ListTermsAsync(Taste, Taste, terms, cancellationToken),
            await ListBrandsAsync(found, cancellationToken),
            new("available", Options(new() { ["true"] = await CountAvailableAsync(found, cancellationToken) },
                _available ? ["true"] : [], _ => "พร้อมขาย"))
        ];
        foreach (var (field, parameter) in CategoryFields.Where(item => TaxonomySchema.AllowsField(_category, item.Field)))
            filters.Add(await ListTermsAsync(field, parameter, terms, cancellationToken));
        return [.. filters.Where(filter => filter.Options.Count > 0)];
    }

    /// <summary>A filter that the category does not have is ignored. Without a category, only taste counts.</summary>
    private bool Applies(string field, string? category) =>
        _chosen.ContainsKey(field) && (field is Brand or Taste || TaxonomySchema.AllowsField(category, field));

    /// <param name="category">Instead of the chosen one. Null is all of them.</param>
    /// <param name="except">A filter to leave out, to count its options.</param>
    private IQueryable<DiscoverableProduct> Select(string? category, string? except = null)
    {
        var products = _products;
        if (category is not null)
            products = products.Where(row => row.Revision.Category == category);
        foreach (var field in _chosen.Keys.Where(field => field != except && field != Format && Applies(field, category)))
        {
            if (field == Brand)
            {
                var brands = _brands.Where(brand => _chosen[Brand].Contains(brand.Value.Slug)).Select(brand => brand.Key).ToArray();
                products = products.Where(row => brands.Contains(row.Revision.BrandId));
            }
            else
            {
                var terms = TermsOf(field, category);
                products = products.Where(row => row.Revision.Terms.Any(used => terms.Contains(used.TermId)));
            }
        }

        var byFormat = except != Format && Applies(Format, category);
        if (!byFormat && !HasPrice && !_available)
            return products;
        var sizes = Sizes(byFormat ? TermsOf(Format, category) : null);
        return products.Where(row => sizes.Any(size => size.BrandId == row.Revision.BrandId
            && size.ProductId == row.Revision.ProductId && size.RevisionId == row.Revision.Id));
    }

    /// <summary>The sizes that fit the price, the availability and one of the formats together, with their live values.</summary>
    private IQueryable<RevisionVariant> Sizes(Guid[]? formats)
    {
        var sizes = _context.Set<RevisionVariant>().AsNoTracking();
        sizes = HasPrice || _available
            ? sizes.Where(size => (size.Offer == null ? size.Availability : size.Offer.Availability) == "available")
            : sizes.Where(size => (size.Offer == null ? size.Availability : size.Offer.Availability) != "discontinued");
        if (_from is { } from)
            sizes = sizes.Where(size => (size.Offer == null ? size.Satang : size.Offer.Satang) >= from);
        if (_to is { } to)
            sizes = sizes.Where(size => (size.Offer == null ? size.Satang : size.Offer.Satang) <= to);
        return formats is null ? sizes : sizes.Where(size => formats.Contains(size.Format));
    }

    private Guid[] TermsOf(string field, string? category) =>
    [
        .. _terms.Where(term => term.Field == field && (category is null || term.Category == category)
            && _chosen[field].Contains(term.Code)).Select(term => term.Id)
    ];

    private async Task<Dictionary<string, int>> CountCategoriesAsync(
        IReadOnlyCollection<FoundProduct> found, CancellationToken cancellationToken)
    {
        if (CategoryFields.Any(item => _chosen.ContainsKey(item.Field)))
        {
            // Each category has its own filters, so these values can count in one and not in another.
            Dictionary<string, int> counts = [];
            foreach (var category in TaxonomySchema.CategoryLabels.Keys)
                counts[category] = await Select(category).CountAsync(cancellationToken);
            return counts;
        }
        return _category is null
            ? found.GroupBy(row => row.Category).ToDictionary(group => group.Key, group => group.Count())
            : await Select(null).GroupBy(row => row.Revision.Category)
                .Select(group => new { group.Key, Count = group.Count() })
                .ToDictionaryAsync(group => group.Key, group => group.Count, cancellationToken);
    }

    private async Task<ProductFilter> ListBrandsAsync(
        IReadOnlyCollection<FoundProduct> found, CancellationToken cancellationToken)
    {
        var counts = _chosen.ContainsKey(Brand)
            ? await Select(_category, except: Brand).GroupBy(row => row.Revision.BrandId)
                .Select(group => new { group.Key, Count = group.Count() })
                .ToDictionaryAsync(group => group.Key, group => group.Count, cancellationToken)
            : found.GroupBy(row => row.BrandId).ToDictionary(group => group.Key, group => group.Count());
        var names = _brands.Values.ToDictionary(brand => brand.Slug, brand => brand.Name);
        var options = Options(counts.ToDictionary(pair => _brands[pair.Key].Slug, pair => pair.Value),
            _chosen.GetValueOrDefault(Brand) ?? [], names.GetValueOrDefault);
        return new(Brand, [.. options.OrderBy(option => option.Label, ByName).ThenBy(option => option.Value, StringComparer.Ordinal)]);
    }

    private async Task<int> CountAvailableAsync(IReadOnlyCollection<FoundProduct> found, CancellationToken cancellationToken)
    {
        if (_available || HasPrice)
            return found.Count;
        if (!Applies(Format, _category))
            return found.Count(row => row.Buyable);
        // The available size must have the format.
        var sizes = Sizes(TermsOf(Format, _category))
            .Where(size => (size.Offer == null ? size.Availability : size.Offer.Availability) == "available");
        return await Chosen.CountAsync(row => sizes.Any(size => size.BrandId == row.Revision.BrandId
            && size.ProductId == row.Revision.ProductId && size.RevisionId == row.Revision.Id), cancellationToken);
    }

    /// <param name="shared">The counts for filters without a choice.</param>
    private async Task<ProductFilter> ListTermsAsync(
        string field, string parameter, Dictionary<Guid, int> shared, CancellationToken cancellationToken)
    {
        var chosen = _chosen.GetValueOrDefault(field) ?? [];
        var counts = shared;
        if (field == Format)
            counts = await CountFormatsAsync(cancellationToken);
        else if (chosen.Length > 0)
            counts = await CountTermsAsync(Select(_category, except: field), cancellationToken);
        // Without a category, the same taste is a term of each of them.
        var terms = _terms.Where(term => term.Field == field).ToList();
        var byCode = terms.GroupBy(term => term.Code)
            .ToDictionary(group => group.Key, group => group.Sum(term => counts.GetValueOrDefault(term.Id)));
        return new(parameter, Options(byCode, chosen, code => terms
            .Where(term => term.Code == code && (term.Category == _category || !TaxonomySchema.CategoryLabels.ContainsKey(_category ?? "")))
            .OrderBy(term => term.Id).FirstOrDefault()?.Label));
    }

    private static Task<Dictionary<Guid, int>> CountTermsAsync(
        IQueryable<DiscoverableProduct> products, CancellationToken cancellationToken) =>
        products.SelectMany(row => row.Revision.Terms).GroupBy(used => used.TermId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Key, group => group.Count, cancellationToken);

    private Task<Dictionary<Guid, int>> CountFormatsAsync(CancellationToken cancellationToken) =>
        (from row in Select(_category, except: Format)
         join size in Sizes(null) on new { row.Revision.BrandId, row.Revision.ProductId, RevisionId = row.Revision.Id }
             equals new { size.BrandId, size.ProductId, size.RevisionId }
         select new { size.Format, size.ProductId }).Distinct()
            .GroupBy(size => size.Format).Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Key, group => group.Count, cancellationToken);

    /// <summary>Options with products, and the chosen ones. The one with the most products comes first.</summary>
    private static List<ProductFilterOption> Options(
        Dictionary<string, int> counts, string[] chosen, Func<string, string?> labelOf) =>
    [
        .. counts.Where(pair => pair.Value > 0).Select(pair => pair.Key).Union(chosen)
            .Select(value => new ProductFilterOption(
                value, labelOf(value) ?? value, counts.GetValueOrDefault(value), chosen.Contains(value)))
            .OrderByDescending(option => option.Count).ThenBy(option => option.Label, ByName)
            .ThenBy(option => option.Value, StringComparer.Ordinal)
    ];
}
