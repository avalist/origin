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
    public const string BrandUserReset = "brand_user.reset";
    public const string BrandUserRevoked = "brand_user.revoked";
    public const string BrandUserSignedIn = "brand_user.signed_in";
    public const string BrandUserSignInFailed = "brand_user.sign_in_failed";
    public const string BrandUserRecoveryCodeUsed = "brand_user.recovery_code_used";
    public const string BrandUserAuthenticatorEnrolled = "brand_user.authenticator_enrolled";
    public const string BrandUserSignedOut = "brand_user.signed_out";
    public const string AccessDenied = "access.denied";
    public const string AuditRead = "audit.read";
    public const string StageApproved = "stage.approved";
    public const string StagePaused = "stage.paused";
    public const string StageReopened = "stage.reopened";
    public const string StageRevoked = "stage.revoked";
    public const string WorkReplayed = "work.replayed";
    public const string BrandRegistered = "brand.registered";
    public const string BrandChanged = "brand.changed";
    public const string InvitationIssued = "invitation.issued";
    public const string InvitationResent = "invitation.resent";
    public const string InvitationRevoked = "invitation.revoked";
    public const string InvitationAccepted = "invitation.accepted";
    public const string MembershipStarted = "membership.started";
    public const string MembershipRightsChanged = "membership.rights_changed";
    public const string MembershipEnded = "membership.ended";
    public const string AgreementAccepted = "agreement.accepted";
    public const string VerificationSubmitted = "verification.submitted";
    public const string VerificationDecided = "verification.decided";
    public const string VerificationWithdrawn = "verification.withdrawn";
    public const string EvidenceOpened = "evidence.opened";
    public const string EvidenceRemoved = "evidence.removed";
    public const string ChannelAdded = "channel.added";
    public const string ChannelChanged = "channel.changed";
    public const string ChannelRemoved = "channel.removed";
    public const string ChannelReviewStarted = "channel.review_started";
    public const string ChannelDecided = "channel.decided";
    public const string EnforcementRecorded = "enforcement.recorded";
    public const string EnforcementLifted = "enforcement.lifted";
}