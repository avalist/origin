using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Catalogue.Domain;

internal static class ListingError
{
    /// <summary>The draft and its images cannot change until the version is decided or recalled.</summary>
    public static Error Waiting() =>
        Error.Conflict("listing_waiting", "A submitted version waits for a decision. Recall it to change the draft.");

    /// <summary>Goes with one validation error for each part of <see cref="ProductDraft.Missing"/>.</summary>
    public static Error Incomplete() => Error.Rejected("listing_incomplete", "Some required parts are missing or retired.");

    /// <summary>The same for a version of another product or brand.</summary>
    public static Error Unknown() => Error.NotFound("listing_unknown", "This version was not found.");

    /// <summary>An operator was first.</summary>
    public static Error Decided() => Error.Conflict("listing_decided", "The version was already decided. Load it again.");

    /// <summary>The brand recalled it.</summary>
    public static Error NotWaiting() => Error.Conflict("listing_not_waiting", "The version no longer waits for a decision.");

    /// <summary>The operator did not see the version as it is now.</summary>
    public static Error Changed() => Error.Conflict("listing_changed", "The version has changed. Load it again.");

    public static Error BrandNotEligible() =>
        Error.Conflict("listing_brand_not_eligible", "The brand is not approved for this category now.");

    public static Error TermRetired() =>
        Error.Conflict("listing_term_retired", "A term of this version was retired. Ask the brand to correct it.");

    public static Error EndInvalid() =>
        Error.Validation("ends_on_invalid", "Choose a day from today to 12 months ahead.", "endsOn");

    /// <summary>There is no approval to withdraw, or it already ended.</summary>
    public static Error NotApproved() => Error.Conflict("listing_not_approved", "The version has no approval that counts.");
}
