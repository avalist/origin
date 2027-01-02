namespace Origin.BuildingBlocks.Brands;

/// <summary>A brand whose products can be listed beside those of other brands.</summary>
/// <param name="Slug">The address of its shop.</param>
/// <param name="PublicName">The name that an operator approved.</param>
/// <param name="Categories">The approved scope. Nothing outside it may be shown.</param>
/// <param name="HiddenProducts">The products that an operator hides.</param>
/// <param name="HiddenUpdates">The updates that an operator hides.</param>
public sealed record DiscoverableBrand(Guid Id, string Slug, string PublicName, IReadOnlyList<string> Categories,
    IReadOnlySet<Guid> HiddenProducts, IReadOnlySet<Guid> HiddenUpdates);

/// <summary>
/// Every brand that is approved, not hidden, active and has a shop address, by the same rules as
/// <see cref="IVerifiedBrands"/> and <see cref="IRestrictions"/>. The Seller module implements it. Ask for every request
/// and never cache the answer. It is never permission to show anything: the caller also asks whether the brand may
/// publish.
/// </summary>
public interface IDiscoverableBrands
{
    /// <summary>In no particular order.</summary>
    Task<IReadOnlyList<DiscoverableBrand>> ListAsync(CancellationToken cancellationToken);
}
