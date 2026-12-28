namespace Origin.BuildingBlocks.Security;

/// <summary>Lets another module ask about brands. The Seller module implements it.</summary>
public interface IBrandDirectory
{
    Task<bool> ExistsAsync(Guid brandId, CancellationToken cancellationToken);

    /// <summary>The names of those of the brands that exist.</summary>
    Task<IReadOnlyDictionary<Guid, string>> FindNamesAsync(
        IReadOnlyCollection<Guid> brandIds, CancellationToken cancellationToken);
}
