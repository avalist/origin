namespace Origin.BuildingBlocks.Brands;

/// <summary>
/// Whether anyone can open the storefront of a brand now. The Content module implements it. Ask every time and never
/// cache the answer, because an operator can hide the brand or its storefront at any moment.
/// </summary>
public interface IPublicStorefronts
{
    /// <summary>Also false if the brand does not exist, has no shop address or has not published anything.</summary>
    Task<bool> IsShownAsync(Guid brandId, CancellationToken cancellationToken);
}
