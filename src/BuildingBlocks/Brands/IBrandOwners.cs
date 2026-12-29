namespace Origin.BuildingBlocks.Brands;

/// <summary>Lets another module write to the owner of a brand. The Seller module implements it.</summary>
public interface IBrandOwners
{
    /// <summary>
    /// The address of whoever owns the brand now, or null if it has no owner who can sign in. Ask just before
    /// sending, and do not store or log the answer.
    /// </summary>
    Task<string?> FindEmailAsync(Guid brandId, CancellationToken cancellationToken);
}
