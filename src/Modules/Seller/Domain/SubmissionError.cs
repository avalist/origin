using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class SubmissionError
{
    /// <summary>The owner cannot change anything until an operator decides.</summary>
    public static Error Waiting() =>
        Error.Conflict("submission_waiting", "The submission waits for a decision and cannot be changed");

    /// <summary>There is no draft any more, or it is not the version that the owner saw.</summary>
    public static Error Changed() =>
        Error.Conflict("submission_changed", "The draft was changed in the meantime. Load it again.");

    /// <summary>The same for a draft, which operators do not see, and for a version of another brand.</summary>
    public static Error Unknown() => Error.NotFound("submission_unknown", "The submission does not exist");

    /// <summary>Another operator was first.</summary>
    public static Error Decided() =>
        Error.Conflict("submission_decided", "The submission was already decided. Load it again.");

    /// <summary>Goes with one validation error for each part to fix.</summary>
    public static Error Incomplete() =>
        Error.Rejected("submission_incomplete", "Some required parts are missing or have expired");

    public static Error AgreementRequired() =>
        Error.Conflict("agreement_required", "Accept the current seller agreement first");

    public static Error OwnerMustAcceptAgreement() =>
        Error.Conflict("agreement_required", "The owner has not accepted the current seller agreement");
}

internal static class ApprovalError
{
    /// <summary>Goes with one validation error for each document that expired.</summary>
    public static Error EvidenceExpired() =>
        Error.Conflict("evidence_expired", "A required document has expired since the brand submitted it");

    public static Error EndInvalid() => Error.Validation(
        "ends_on_invalid", "Choose today or a later day, at most 12 months ahead and before a required document expires.",
        "endsOn");

    /// <summary>There is no approval, or it already ended.</summary>
    public static Error NotApproved() => Error.Conflict("not_approved", "The brand has no approval that is in force");
}

internal static class EvidenceError
{
    /// <summary>The same for a file that was removed, is not stored yet or belongs to another brand.</summary>
    public static Error Unknown() => Error.NotFound("file_unknown", "The file does not exist or was removed");

    public static Error InUse() =>
        Error.Conflict("file_in_use", "The file belongs to a submitted version and cannot be removed");

    public static Error Limit() =>
        Error.Conflict("file_limit", $"A version can have at most {VerificationLimits.Files} files");

    /// <summary>There is no malware scanner yet, so only synthetic files in Development are taken.</summary>
    public static Error UploadsDisabled() => Error.Forbidden("uploads_disabled", "Files cannot be uploaded here yet");
}
