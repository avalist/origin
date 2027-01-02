namespace Origin.BuildingBlocks.Brands;

/// <summary>What is hidden of a brand now, apart from the brand itself.</summary>
/// <param name="HidesStorefront">An operator hides the storefront.</param>
/// <param name="HidesAllProducts">Nobody from the brand has signed in for a long time, so all its products are hidden.</param>
/// <param name="HiddenProducts">The products that an operator hides.</param>
/// <param name="HiddenUpdates">The updates that an operator hides.</param>
public sealed record BrandRestrictions(bool HidesStorefront, bool HidesAllProducts, IReadOnlySet<Guid> HiddenProducts,
    IReadOnlySet<Guid> HiddenUpdates);

/// <summary>
/// Says which products of a brand are hidden, by an operator or because the brand is inactive, and whether an operator
/// hides its storefront or an update. The Seller module implements it. Ask every time and never cache the answer. A hidden brand is not here: <see cref="IVerifiedBrands"/> leaves it out.
/// </summary>
public interface IRestrictions
{
    Task<BrandRestrictions> FindAsync(Guid brandId, CancellationToken cancellationToken);
}
