using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Identity.Domain;

internal static class OperatorError
{
    public static Error AlreadyExists() =>
        Error.Conflict("operator.already_exists", "An account with this email already exists.");

    public static Error InvalidEmail() =>
        Error.Validation("operator.invalid_email", "Give a valid email address.", "email");

    public static Error NotFound() => Error.NotFound("operator.not_found", "No operator has this email.");

    public static Error Revoked() => Error.Conflict("operator.revoked", "This operator is revoked.");
}
