namespace Origin.BuildingBlocks.Security;

/// <summary>
/// Lets another module reach operators. An operator is active from being added until being revoked, also while
/// setup is not finished.
/// </summary>
public interface IOperatorDirectory
{
    Task<IReadOnlyList<Guid>> ListActiveAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The address of an active operator, or null. Ask just before sending, and do not store or log the answer.
    /// </summary>
    Task<string?> FindActiveEmailAsync(Guid accountId, CancellationToken cancellationToken);
}
