namespace Origin.BuildingBlocks.Brands;

/// <summary>
/// What consumers may know about a brand: the version that an operator approved, and its live channels.
/// Nothing here says which documents exist.
/// </summary>
/// <param name="Categories">The approved scope. The brand may not sell anything outside it.</param>
/// <param name="Roles">Some of <c>maker</c>, <c>importer</c> and <c>reseller</c>.</param>
/// <param name="Address">The rest of the address, or null unless the owner chose to publish it.</param>
/// <param name="CheckedAt">When the operator approved these facts, apart from the channels.</param>
/// <param name="Channels">The live ones. Nobody proved that they belong to the brand. An approval needs none.</param>
public sealed record PublicBrandFacts(
    string PublicName, string LegalName, IReadOnlyList<string> Categories, IReadOnlyList<string> Roles,
    string District, string Province, PublicBrandAddress? Address, string? PublicEmail, string? PublicPhone,
    DateTimeOffset CheckedAt, IReadOnlyList<PublicBrandChannel> Channels);

public sealed record PublicBrandAddress(string AddressLine, string Subdistrict, string PostalCode);

/// <param name="Id">Names the channel. Its address can change.</param>
/// <param name="Type">
/// <c>website</c>, <c>facebook</c>, <c>instagram</c>, <c>line</c>, <c>tiktok</c>, <c>shopee</c>, <c>lazada</c> or
/// <c>other</c>.
/// </param>
/// <param name="Address">An https address on a public host.</param>
public sealed record PublicBrandChannel(Guid Id, string Type, string Address);

/// <summary>A brand whose approval counts. Its scope is the categories and roles of <paramref name="Facts"/>.</summary>
public sealed record VerifiedBrand(PublicBrandFacts Facts);

/// <summary>
/// Says whether a brand is approved, and for what. The Seller module implements it. Ask every time and never cache
/// the answer, because an operator can withdraw an approval or hide the brand at any moment. It approves no product or campaign.
/// </summary>
public interface IVerifiedBrands
{
    /// <summary>Null if the brand does not exist, its approval is missing or withdrawn, or an operator hides it.</summary>
    Task<VerifiedBrand?> FindAsync(Guid brandId, CancellationToken cancellationToken);
}
