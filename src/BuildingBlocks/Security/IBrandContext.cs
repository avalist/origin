namespace Origin.BuildingBlocks.Security;

/// <summary>
/// The brand of the current request, taken from the caller's active membership. The Seller module implements it.
/// It can be read only after an access check of a <see cref="BrandAccessAttribute"/> has passed. Filter every query
/// of brand-owned data by <see cref="BrandId"/>.
/// </summary>
public interface IBrandContext
{
    Guid BrandId { get; }

    Guid MembershipId { get; }

    BrandRole Role { get; }

    /// <summary>Recheck the admitted membership after a slow operation such as an upload.</summary>
    Task<bool> StillHasRightAsync(string right, CancellationToken cancellationToken);
}
