using System.Text.Json.Serialization;

namespace Origin.Modules.Catalogue.Domain;

internal sealed record Product(Guid BrandId, Guid Id, string Category)
{
    /// <summary>
    /// When a version was <c>published</c> for the first time, so after the review if there was one. It never changes
    /// again. Null until then.
    /// </summary>
    public DateTimeOffset? FirstPublishedAt { get; private set; }

    /// <summary>Call it in the transaction that publishes a version. Only the first call counts.</summary>
    public void WasPublished(DateTimeOffset at) => FirstPublishedAt ??= at;

    /// <summary>
    /// Whether a size of the published version was <c>available</c> at the last change. Hiding the product or taking it
    /// down does not change it.
    /// </summary>
    public bool OnSale { get; private set; }

    /// <summary>When it stopped being on sale. Null while it is on sale, and if it never was.</summary>
    public DateTimeOffset? OffSaleSince { get; private set; }

    /// <summary>
    /// Call it whenever live availability may have changed. Returns whether the product is back in stock, which is news
    /// only after it was missing for a while and not soon after <paramref name="lastRestock"/>.
    /// </summary>
    public bool IsRestock(bool onSale, DateTimeOffset now, DateTimeOffset? lastRestock)
    {
        if (OnSale == onSale)
            return false;
        var since = OffSaleSince;
        (OnSale, OffSaleSince) = (onSale, onSale ? null : now);
        return onSale && now - since >= Restock.ShortestAbsence
            && (lastRestock is null || now - lastRestock >= Restock.ShortestInterval);
    }
}

internal sealed record DraftTaste(Guid BrandId, Guid ProductId, Guid TermId);
internal sealed record DraftTag(Guid BrandId, Guid ProductId, Guid TermId);

internal sealed class ProductDraft
{
    public const int TitleLength = 200;
    public const int DescriptionLength = 5000;
    public const int ClaimsLength = 2000;
    public const int NotesLength = 1000;

    public required Guid BrandId { get; init; }
    public required Guid ProductId { get; init; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public string? Claims { get; set; }
    public string? Notes { get; set; }
    public Guid? PrimaryTaste { get; set; }
    public List<DraftTaste> Tastes { get; } = [];
    public List<DraftTag> Tags { get; } = [];
    public required AttributeDocument Attributes { get; set; }
    public Guid? CoverImageId { get; set; }
    public List<ProductImage> Images { get; } = [];
    public List<ProductVariant> Variants { get; } = [];
    public int Version { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static bool ValidTitle(string? title) => !string.IsNullOrWhiteSpace(title) && IsText(title);

    public static bool IsText(string? value) => value?.Contains('\0') != true;

    public static bool Fits(string? value, int length) => value is null || value.Length <= length;

    public void Advance(DateTimeOffset now)
    {
        Version++;
        UpdatedAt = now;
    }

    /// <summary>
    /// Takes over live changes, so that the next publication does not bring an old value back. Values that were waiting
    /// stay. Returns whether the draft changed, and then it has a new version.
    /// </summary>
    public bool Follow(IEnumerable<OfferChange> changes, DateTimeOffset now)
    {
        // Every variant follows, so this must not stop at the first one.
        var followed = changes.Count(change => Variants.Find(row => row.Id == change.After.VariantId)?.Follow(change) == true);
        if (followed == 0)
            return false;
        Advance(now);
        return true;
    }

    public IEnumerable<Guid> TermIds() =>
        Attributes.Values.Terms(Attributes.Category).Where(pair => pair.Id.HasValue).Select(pair => pair.Id!.Value)
            .Concat(Variants.SelectMany(row => row.TermIds()))
            .Concat(Tastes.Select(row => row.TermId)).Concat(Tags.Select(row => row.TermId))
            .Distinct();

    /// <summary>What a complete draft still needs, including the fields whose retired terms must be replaced.</summary>
    public string[] Missing(IEnumerable<TaxonomyTerm> retired) =>
        [.. MissingSections(), .. retired.Select(term => term.Field).Distinct()];

    private IEnumerable<string> MissingSections()
    {
        if (string.IsNullOrWhiteSpace(Description))
            yield return "description";
        foreach (var (field, id) in Attributes.Values.Terms(Attributes.Category))
            if (id is null)
                yield return field;
        if (Attributes.Category == "craft_chocolate" && Attributes.Values.CacaoPercentage is null)
            yield return "cacao_percentage";
        if (CoverImageId is null)
            yield return "images";
        if (PrimaryTaste is null)
            yield return "tastes";
        if (Variants.Count == 0)
            yield return "variants";
    }
}

internal sealed record AttributeDocument(int Version, string Category, AttributesV1 Values);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record AttributesV1(
    Guid? Origin = null, Guid? Process = null, Guid? Roast = null, Guid? Type = null,
    Guid? Processing = null, Guid? IntendedUse = null, Guid? CacaoOrigin = null, int? CacaoPercentage = null)
{
    private (string Field, Guid? Id)[] Fields =>
    [
        ("origin", Origin), ("process", Process), ("roast", Roast), ("type", Type),
        ("processing", Processing), ("intended_use", IntendedUse), ("cacao_origin", CacaoOrigin)
    ];

    public IEnumerable<(string Field, Guid? Id)> Terms(string category) =>
        Fields.Where(pair => TaxonomySchema.AllowsField(category, pair.Field));

    public bool Fits(string category) =>
        (CacaoPercentage is null || (category == "craft_chocolate" && CacaoPercentage is >= 1 and <= 100))
        && Fields.All(pair => pair.Id is null || TaxonomySchema.AllowsField(category, pair.Field));
}
