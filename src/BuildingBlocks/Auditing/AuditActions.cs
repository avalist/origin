namespace Origin.BuildingBlocks.Auditing;

public static class AuditActions
{
    public const string OperatorAdded = "operator.added";
    public const string OperatorReset = "operator.reset";
    public const string OperatorRevoked = "operator.revoked";
    public const string OperatorSignedIn = "operator.signed_in";
    public const string OperatorSignInFailed = "operator.sign_in_failed";
    public const string OperatorRecoveryCodeUsed = "operator.recovery_code_used";
    public const string OperatorAuthenticatorEnrolled = "operator.authenticator_enrolled";
    public const string OperatorSignedOut = "operator.signed_out";
    public const string AccessDenied = "access.denied";
    public const string AuditRead = "audit.read";
}