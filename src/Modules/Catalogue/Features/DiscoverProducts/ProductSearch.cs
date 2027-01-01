using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.DiscoverProducts;

/// <summary>A search that was read against the current terms and the brands that can be shown now.</summary>
internal sealed class ProductSearch
{
    public const string Invalid = "search_invalid";

    private readonly CatalogueDbContext _context;
    private readonly string _search;
    private readonly IReadOnlyDictionary<Guid, string> _brands;
    private IReadOnlyList<SearchedWord> _words;

    private ProductSearch(CatalogueDbContext context, string search, IReadOnlyDictionary<Guid, string> brands,
        IReadOnlyList<SearchedWord> words) =>
        (_context, _search, _brands, _words) = (context, search, brands, words);

    public static string TooLong => $"Search with at most {SearchText.Length} characters and {SearchText.Words} words.";

    /// <summary>
    /// Null if there is nothing to search for, also if the text has only punctuation. Fails if the normalized text has too
    /// many words: one character can become several, and each word makes the query deeper, up to a stack overflow.
    /// </summary>
    public static async Task<Result<ProductSearch?>> ReadAsync(CatalogueDbContext context, DiscoverableProducts.Snapshot snapshot,
        string? text, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Result<ProductSearch?>.Success(null);
        var search = await context.Database.SqlQuery<string>($"""SELECT catalogue.search_form({text}) AS "Value" """)
            .SingleAsync(cancellationToken);
        if (search.Length == 0)
            return Result<ProductSearch?>.Success(null);
        if (search.Split(' ').Length > SearchText.Words)
            return Error.Validation(Invalid, TooLong, "q");

        var vocabulary = await context.Database.SqlQuery<KnownWord>($"""
            SELECT category, id AS term_id, catalogue.search_form(label) AS form FROM catalogue.terms WHERE field <> 'grind'
            UNION SELECT category, id, catalogue.search_form(code) FROM catalogue.terms WHERE field <> 'grind'
            UNION SELECT listed.category, term.id, catalogue.search_form(listed.word)
                FROM catalogue.search_words listed
                JOIN catalogue.terms term USING (category, field, code)
            UNION SELECT category, NULL, catalogue.search_form(word) FROM catalogue.search_words WHERE field = 'category'
            UNION SELECT category, NULL, catalogue.search_form(code) FROM catalogue.search_words WHERE field = 'category'
            """).ToListAsync(cancellationToken);
        var ids = snapshot.Brands.Keys.ToArray();
        var names = ids.Select(id => snapshot.Brands[id].PublicName).ToArray();
        var brands = await context.Database.SqlQuery<BrandForm>($"""
            SELECT id, catalogue.search_form(name) AS form FROM unnest({ids}, {names}) AS brand (id, name)
            """).ToDictionaryAsync(brand => brand.Id, brand => brand.Form, cancellationToken);

        var found = new ProductSearch(context, search, brands, SearchText.Read(search, vocabulary));
        await found.SplitAsync(snapshot.Versions(), cancellationToken);
        return found;
    }

    public IQueryable<ListingRevision> Match(IQueryable<ListingRevision> versions) =>
        _words.Aggregate(versions, (rows, word) => Match(rows, word, inNotes: true));

    /// <summary>How well each product matches. 1 is the best.</summary>
    public async Task<IReadOnlyDictionary<Guid, int>> RankAsync(
        IReadOnlyCollection<FoundProduct> found, CancellationToken cancellationToken)
    {
        // Also those that cannot be listed, because only the found ones are looked up.
        var withoutNotes = await _words.Aggregate(
                _context.ListingRevisions.AsNoTracking().Where(row => row.Status == RevisionStatus.Published),
                (rows, word) => Match(rows, word, inNotes: false))
            .Select(row => row.Id).ToHashSetAsync(cancellationToken);
        var gap = GapOf(_search);
        var search = Close(_search, gap);
        return found.ToDictionary(row => row.Id, row => Close(row.SearchTitle, gap) switch
        {
            var title when title == search => 1,
            var title when title.StartsWith(search, StringComparison.Ordinal) => 2,
            var title when title.Contains(search, StringComparison.Ordinal) => 3,
            _ when Close(_brands[row.BrandId], gap).StartsWith(search, StringComparison.Ordinal) => 4,
            _ when withoutNotes.Contains(row.RevisionId) => 5,
            _ => 6
        });
    }

    /// <summary>
    /// Replaces words that no product has as a whole by the known words inside them. A repeated word is kept once, because
    /// it would only make the query deeper.
    /// </summary>
    private async Task SplitAsync(IQueryable<ListingRevision> versions, CancellationToken cancellationToken)
    {
        List<SearchedWord> words = [];
        foreach (var word in _words)
        {
            if (word.Parts.Count == 0 || await Match(versions, word, inNotes: true).AnyAsync(cancellationToken))
                words.Add(word);
            else
                words.AddRange(word.Parts);
        }
        _words = [.. words.DistinctBy(word => word.Text)];
    }

    private IQueryable<ListingRevision> Match(IQueryable<ListingRevision> versions, SearchedWord word, bool inNotes)
    {
        var gap = GapOf(word.Text);
        var text = Close(word.Text, gap);
        var brands = _brands.Where(brand => Close(brand.Value, gap).Contains(text, StringComparison.Ordinal))
            .Select(brand => brand.Key).ToArray();
        var terms = word.Known.Select(known => known.TermId).OfType<Guid>().ToArray();
        var categories = word.Known.Where(known => known.TermId is null).Select(known => known.Category).ToArray();
        // By ID, because PostgreSQL overrates a condition on each version so much that it compiles the query first.
        var withTerm = _context.Set<RevisionTerm>().Where(used => terms.Contains(used.TermId)).Select(used => used.RevisionId);
        return versions.Where(row =>
            EF.Property<string>(row, ListingMapping.SearchTitle).Replace(gap, "").Contains(text)
            || (inNotes && EF.Property<string>(row, ListingMapping.SearchNotes).Replace(gap, "").Contains(text))
            || brands.Contains(row.BrandId)
            || categories.Contains(row.Category)
            || withTerm.Contains(row.Id));
    }

    /// <summary>
    /// What to take out of both sides before comparing. Spaces do not separate words in Thai, so they do not count there.
    /// Otherwise nothing, which PostgreSQL accepts in <c>replace</c>.
    /// </summary>
    private static string GapOf(string text) => text.All(char.IsAscii) ? "" : " ";

    private static string Close(string text, string gap) =>
        gap.Length == 0 ? text : text.Replace(gap, "", StringComparison.Ordinal);

    private sealed record BrandForm(Guid Id, string Form);
}
