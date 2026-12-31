namespace Origin.BuildingBlocks.Brands;

/// <summary>
/// Which brand a public shop address belongs to. The Seller module implements it. It is never permission to show
/// anything: a brand keeps its address while it is hidden or not approved.
/// </summary>
public interface IShopAddresses
{
    /// <param name="slug">Compared exactly with the stored form, which has small letters.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>Null if no brand has this address.</returns>
    Task<Guid?> FindBrandAsync(string slug, CancellationToken cancellationToken);

    /// <summary>Null if the owner of the brand has not chosen an address yet, or there is no such brand.</summary>
    Task<string?> FindSlugAsync(Guid brandId, CancellationToken cancellationToken);
}
