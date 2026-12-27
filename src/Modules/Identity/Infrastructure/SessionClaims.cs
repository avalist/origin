using System.Security.Claims;
using Origin.Modules.Identity.Domain;

namespace Origin.Modules.Identity.Infrastructure;

internal static class SessionClaims
{
    /// <summary>
    /// The session ID is the name identifier. A CSRF token is tied to it, so a token from before a sign-in step
    /// stops working after it.
    /// </summary>
    public const string SessionId = ClaimTypes.NameIdentifier;

    public const string AccountId = "origin:account";
    public const string Stage = "origin:stage";

    public static string Name(SessionStage stage) => stage switch
    {
        SessionStage.MfaRequired => "mfa_required",
        SessionStage.Enrolling => "enrolling",
        SessionStage.Setup => "setup",
        SessionStage.Active => "active",
        _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, "Unknown session stage.")
    };
}
