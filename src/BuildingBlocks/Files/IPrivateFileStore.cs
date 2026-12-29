using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Files;

/// <summary>
/// Stores files that only the API may hand out, after its own access checks. A caller chooses a random key that says
/// nothing about the file. Every method fails with <see cref="FileErrors.Unavailable"/> while storage cannot be used.
/// </summary>
public interface IPrivateFileStore
{
    /// <summary>
    /// Stores the file, or replaces the one with this key. After a failure or a cancellation it may still have been
    /// stored, so the caller must delete the key.
    /// </summary>
    Task<Result> PutAsync(string key, PrivateFile file, CancellationToken cancellationToken);

    /// <summary>Opens a stored file. The caller disposes the stream.</summary>
    Task<Result<Stream>> OpenAsync(string key, CancellationToken cancellationToken);

    /// <summary>Deletes a file. One that does not exist counts as deleted.</summary>
    Task<Result> DeleteAsync(string key, CancellationToken cancellationToken);
}
