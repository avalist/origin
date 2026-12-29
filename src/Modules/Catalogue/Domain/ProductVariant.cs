using System.Globalization;
using System.Text.Json.Serialization;

namespace Origin.Modules.Catalogue.Domain;

internal sealed record ProductVariant(Guid BrandId, Guid ProductId, Guid Id, int Grams, Guid Format,
    Guid? Grind, long Satang, string Availability)
{
    private static readonly string[] Priority = ["available", "coming_soon", "sold_out", "discontinued"];

    public static bool IsAvailability(string value) => Priority.Contains(value);

    public static string? DeriveAvailability(IEnumerable<string> statuses) =>
        Priority.FirstOrDefault(statuses.ToHashSet().Contains);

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
    public long? ToSatang()
    {
        if (string.IsNullOrEmpty(PriceThb) || !PriceThb.All(c => char.IsAsciiDigit(c) || c == '.'))
            return null;
        var point = PriceThb.IndexOf('.');
        if (point == 0 || (point >= 0 && PriceThb.Length - point is not (2 or 3)))
            return null;
        if (!decimal.TryParse(PriceThb, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var baht)
            || baht <= 0 || baht > long.MaxValue / 100m)
            return null;
        return checked((long)(baht * 100m));
    }

    public bool Fits(string category, IReadOnlyDictionary<Guid, TaxonomyTerm> terms, ProductVariant? previous)
    {
        return terms.TryGetValue(Format, out var format) && format.Category == category && format.Field == "format"
            && (!format.Retired || previous?.Format == Format) && format.RequiresGrind == Grind.HasValue
            && (Grind is null || (terms.TryGetValue(Grind.Value, out var grind) && grind.Category == category
                && grind.Field == "grind" && (!grind.Retired || previous?.Grind == Grind)));
    }
}
