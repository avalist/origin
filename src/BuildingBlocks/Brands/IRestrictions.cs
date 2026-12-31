namespace Origin.BuildingBlocks.Brands;

/// <summary>What operators hide of a brand now, apart from the brand itself.</summary>
public sealed record BrandRestrictions(bool HidesStorefront, IReadOnlySet<Guid> HiddenProducts);

/// <summary>
/// Says which products and whether the storefront of a brand are hidden by an operator. The Seller module implements it.
/// Ask every time and never cache the answer. A hidden brand is not here: <see cref="IVerifiedBrands"/> leaves it out.
/// </summary>
public interface IRestrictions
{
    Task<BrandRestrictions> FindAsync(Guid brandId, CancellationToken cancellationToken);
}
