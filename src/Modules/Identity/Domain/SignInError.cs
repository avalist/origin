using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Identity.Domain;

internal static class SignInError
{
    /// <summary>The one answer to a refused sign-in, so that it does not tell why.</summary>
    public static Error Failed() => Error.Unauthorized("sign_in_failed", "Check what you entered and try again");

    public static Error CodeInvalid() => Error.Rejected("code_invalid", "The code is not valid");

    public static Error SessionEnded() => Error.Unauthorized("authentication_required", "Sign in to continue");

    public static Error PasswordInvalid() =>
        Error.Validation("password_invalid", "Use 12 to 128 characters.", "password");
}
