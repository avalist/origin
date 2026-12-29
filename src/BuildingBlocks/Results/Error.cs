namespace Origin.BuildingBlocks.Results;

/// <summary>Category of a failure. Transport layers map it, for example to an HTTP status code.</summary>
public enum ErrorType
{
    Unexpected,
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    RateLimited,
    /// <summary>A well-formed request that is refused with its own code, such as a wrong one-time code.</summary>
    Rejected,
    /// <summary>Something this request needs cannot be used right now. Trying again later can work.</summary>
    Unavailable
}

/// <summary>
/// An expected failure. <paramref name="Code"/> is stable and safe for clients to branch on.
/// <paramref name="Message"/> can reach the client, so it must not contain submitted values or internal details.
/// </summary>
public sealed record Error(ErrorType Type, string Code, string Message)
{
    /// <summary>The camelCase path of the invalid field. Set only for validation failures.</summary>
    public string? Field { get; private init; }

    public static Error Unexpected(string code, string message) => new(ErrorType.Unexpected, code, message);

    public static Error Validation(string code, string message, string? field = null) =>
        new(ErrorType.Validation, code, message) { Field = field };

    public static Error Unauthorized(string code, string message) => new(ErrorType.Unauthorized, code, message);

    public static Error Forbidden(string code, string message) => new(ErrorType.Forbidden, code, message);

    public static Error NotFound(string code, string message) => new(ErrorType.NotFound, code, message);

    public static Error Conflict(string code, string message) => new(ErrorType.Conflict, code, message);

    public static Error RateLimited(string code, string message) => new(ErrorType.RateLimited, code, message);

    public static Error Rejected(string code, string message) => new(ErrorType.Rejected, code, message);

    public static Error Unavailable(string code, string message) => new(ErrorType.Unavailable, code, message);
}
