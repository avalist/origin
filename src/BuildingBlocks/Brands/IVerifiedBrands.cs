namespace Origin.BuildingBlocks.Brands;

/// <summary>
/// What consumers may know about a brand, all from the version that an operator approved. Nothing here says which
/// documents exist.
/// </summary>
/// <param name="Categories">The approved scope. The brand may not sell anything outside it.</param>
/// <param name="Roles">Some of <c>maker</c>, <c>importer</c> and <c>reseller</c>.</param>
/// <param name="Address">The rest of the address, or null unless the owner chose to publish it.</param>
/// <param name="CheckedAt">When the operator approved these facts.</param>
public sealed record PublicBrandFacts(
    string PublicName, string LegalName, IReadOnlyList<string> Categories, IReadOnlyList<string> Roles,
    string District, string Province, PublicBrandAddress? Address, string? PublicEmail, string? PublicPhone,
    DateTimeOffset CheckedAt);

public sealed record PublicBrandAddress(string AddressLine, string Subdistrict, string PostalCode);

/// <summary>A brand with a valid approval. Its scope is the categories and roles of <paramref name="Facts"/>.</summary>
public sealed record VerifiedBrand(PublicBrandFacts Facts, DateTimeOffset ValidUntil);

/// <summary>
/// Says whether a brand is approved, and for what. The Seller module implements it. Ask every time and never cache
/// the answer, because an approval can end at any moment. It approves no product or campaign.
/// </summary>
public interface IVerifiedBrands
{
    /// <summary>Null if the brand does not exist, or its approval is missing, expired or withdrawn.</summary>
    Task<VerifiedBrand?> FindAsync(Guid brandId, CancellationToken cancellationToken);
}
