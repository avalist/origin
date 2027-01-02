namespace Origin.BuildingBlocks.Brands;

/// <summary>The short updates that brands write for their followers. The Engagement module implements it.</summary>
public interface IBrandUpdates
{
    /// <summary>
    /// The text of the update now, also of one that an operator hides. Null if it was deleted or this brand never wrote it.
    /// </summary>
    Task<string?> FindTextAsync(Guid brandId, Guid updateId, CancellationToken cancellationToken);
}
