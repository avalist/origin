namespace Origin.Modules.Catalogue.Domain;

/// <summary>The price and availability of one variant.</summary>
internal sealed record Offer(Guid VariantId, long Satang, string Availability);

/// <summary>A variant whose live price, availability or both changed.</summary>
internal sealed record OfferChange(Offer Before, Offer After);

/// <summary>
/// The live price and availability of a variant of a version, stored only after the first change. Until then, what was
/// published counts.
/// </summary>
internal sealed class RevisionOffer
{
    public Guid BrandId { get; init; }
    public Guid ProductId { get; init; }
    public Guid RevisionId { get; init; }
    public Guid VariantId { get; init; }
    public long Satang { get; set; }
    public required string Availability { get; set; }
}
