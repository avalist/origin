namespace Origin.BuildingBlocks.Security;

/// <summary>What the account of an email address can do in the brand area.</summary>
public enum BrandAccountState
{
    /// <summary>No account, or its first setup was never finished.</summary>
    New,

    /// <summary>Password and authenticator exist, so it signs in.</summary>
    Ready,

    /// <summary>Reset on the server and not set up again. Only the setup code from that command starts it.</summary>
    Reset,

    /// <summary>An operator's account, or one revoked on the server.</summary>
    Unavailable
}

/// <summary>Lets another module reach the accounts of brand users. The Identity module implements it.</summary>
public interface IBrandAccounts
{
    Task<BrandAccountState> FindStateAsync(string email, CancellationToken cancellationToken);

    /// <summary>
    /// Creates the account if there is none and puts the cookie of a new setup session on the current response.
    /// False, with nothing changed, when the state is not <see cref="BrandAccountState.New"/>. The caller must
    /// already have proof that the request comes from whoever receives mail at the address.
    /// </summary>
    Task<bool> StartSetupAsync(string email, CancellationToken cancellationToken);

    /// <summary>
    /// The addresses of those of the accounts that exist. Do not store or log the answer.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, string>> FindEmailsAsync(
        IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken);
}
