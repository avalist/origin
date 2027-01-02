namespace Origin.BuildingBlocks.Security;

/// <summary>Who of the consumers is visiting a page that is open to everyone. The Identity module implements it.</summary>
public interface IConsumerContext
{
    /// <summary>
    /// Null for a guest. It reads the session only when called, and counts as use of it, so call it once the page is
    /// known to be shown.
    /// </summary>
    Task<Guid?> FindIdAsync(CancellationToken cancellationToken);
}
