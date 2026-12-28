using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Security;

/// <summary>Who is changed, who says they are doing it, and why.</summary>
public sealed record OperatorCommand(string Email, string PerformedBy, string Reason);

public sealed record SetupCodeIssued(string Code, DateTimeOffset ExpiresAt)
{
    /// <summary>The generated text of a record would put the code into any log that formats it.</summary>
    public override string ToString() => $"Setup code expiring at {ExpiresAt:O}";
}

/// <summary>
/// Adds operators, and resets and revokes any account, of an operator or of a brand user. Only the server command
/// uses this. No endpoint may expose it.
/// </summary>
public interface IOperatorAdministration
{
    Task<Result<SetupCodeIssued>> AddAsync(OperatorCommand command, CancellationToken cancellationToken);

    /// <summary>Removes the password, authenticator, recovery codes and sessions, and issues a new setup code.</summary>
    Task<Result<SetupCodeIssued>> ResetAsync(OperatorCommand command, CancellationToken cancellationToken);

    Task<Result> RevokeAsync(OperatorCommand command, CancellationToken cancellationToken);
}
