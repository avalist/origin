namespace Origin.Modules.Catalogue.Domain;

/// <summary>What a product card says about buying.</summary>
/// <param name="LowestSatang">Among the available sizes. Null if there are none.</param>
/// <param name="PricesDiffer">Whether another available size costs more.</param>
internal sealed record CardOffer(string Availability, long? LowestSatang, bool PricesDiffer)
{
    /// <summary>Null if there are no sizes or all are discontinued. Then the product has no card.</summary>
    public static CardOffer? Of(IEnumerable<Offer> offers)
    {
        var sizes = offers.ToList();
        var availability = ProductVariant.DeriveAvailability(sizes.Select(size => size.Availability));
        if (availability is null or "discontinued")
            return null;

        var prices = sizes.Where(size => size.Availability == "available").Select(size => size.Satang).ToList();
        return prices.Count == 0
            ? new(availability, null, PricesDiffer: false)
            : new(availability, prices.Min(), prices.Min() != prices.Max());
    }
}
