using System.Text.Json.Serialization;

namespace Origin.Modules.Catalogue.Domain;

internal sealed record ProductVariant(Guid BrandId, Guid ProductId, Guid Id, int Grams, Guid Format,
    Guid? Grind, long Satang, string Availability)
{
    /// <summary>Changes in place only when the draft follows a live change.</summary>
    public long Satang { get; private set; } = Satang;

    /// <inheritdoc cref="Satang"/>
    public string Availability { get; private set; } = Availability;

    private static readonly string[] Priority = ["available", "coming_soon", "sold_out", "discontinued"];

    public static bool IsAvailability(string value) => Priority.Contains(value);

    public static string? DeriveAvailability(IEnumerable<string> statuses) =>
        Priority.FirstOrDefault(statuses.ToHashSet().Contains);

    /// <summary>
    /// Takes the new live values where it still has the old ones. A value that was already different is waiting for the
    /// next publication and stays. Returns whether anything changed.
    /// </summary>
    public bool Follow(OfferChange change)
    {
        var (satang, availability) = (Satang, Availability);
        if (Satang == change.Before.Satang)
            Satang = change.After.Satang;
        if (Availability == change.Before.Availability)
            Availability = change.After.Availability;
        return (satang, availability) != (Satang, Availability);
    }

    public IEnumerable<Guid> TermIds()
    {
        yield return Format;
        if (Grind.HasValue)
            yield return Grind.Value;
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record VariantInput(int Grams, Guid Format, Guid? Grind, string PriceThb, string Availability, Guid? Id = null)
{
    public long? ToSatang() => Thb.ToSatang(PriceThb);

    public bool Fits(string category, IReadOnlyDictionary<Guid, TaxonomyTerm> terms, ProductVariant? previous)
    {
        return terms.TryGetValue(Format, out var format) && format.Category == category && format.Field == "format"
            && (!format.Retired || previous?.Format == Format) && format.RequiresGrind == Grind.HasValue
            && (Grind is null || (terms.TryGetValue(Grind.Value, out var grind) && grind.Category == category
                && grind.Field == "grind" && (!grind.Retired || previous?.Grind == Grind)));
    }
}
