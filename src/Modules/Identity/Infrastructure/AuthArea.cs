using Origin.BuildingBlocks.Auditing;
using Microsoft.AspNetCore.Http;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>
/// Everything that differs between operator sign-in and brand sign-in. The endpoints and handlers are shared and
/// take one of these.
/// </summary>
internal sealed record AuthArea(
    SessionAudience Audience, string Path, string NamePrefix, string Tag, string AccountType, string SignedIn,
    string SignInFailed, string RecoveryCodeUsed, string AuthenticatorEnrolled, string SignedOut)
{
    public static AuthArea Admin { get; } = new(
        SessionAudience.Admin, "/admin/auth", "", "Admin", "operator", AuditActions.OperatorSignedIn,
        AuditActions.OperatorSignInFailed, AuditActions.OperatorRecoveryCodeUsed,
        AuditActions.OperatorAuthenticatorEnrolled, AuditActions.OperatorSignedOut);

    public static AuthArea Brand { get; } = new(
        SessionAudience.Brand, "/brand/auth", "Brand", "Brand", "brand_user", AuditActions.BrandUserSignedIn,
        AuditActions.BrandUserSignInFailed, AuditActions.BrandUserRecoveryCodeUsed,
        AuditActions.BrandUserAuthenticatorEnrolled, AuditActions.BrandUserSignedOut);

    public static IReadOnlyList<AuthArea> All { get; } = [Admin, Brand];

    public static AuthArea Of(HttpRequest request) => ApiSecurityExtensions.IsBrandRequest(request) ? Brand : Admin;

    /// <summary>Operators use the admin area and every other account uses the brand area.</summary>
    public bool Admits(bool isOperator) => isOperator == (Audience == SessionAudience.Admin);
}
