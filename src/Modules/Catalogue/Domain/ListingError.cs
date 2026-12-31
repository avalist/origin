using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Catalogue.Domain;

internal static class ListingError
{
    /// <summary>Goes with one validation error for each part of <see cref="ProductDraft.Missing"/>.</summary>
    public static Error Incomplete() => Error.Rejected("listing_incomplete", "Some required parts are missing or retired.");

    /// <summary>The latest version already holds this draft, and is published or in review.</summary>
    public static Error Unchanged() =>
        Error.Conflict("listing_unchanged", "The draft has not changed since the latest version.");

    /// <summary>The same for a version of another product or brand.</summary>
    public static Error Unknown() => Error.NotFound("listing_unknown", "This version was not found.");

    /// <summary>The person did not see the version or its live values as they are now, or it is no longer the latest.</summary>
    public static Error Changed() => Error.Conflict("listing_changed", "The version has changed. Load it again.");

    /// <summary>There is nothing to unpublish, to put into review or to change live.</summary>
    public static Error NotPublished() => Error.Conflict("listing_not_published", "The product is not published.");

    public static Error OffersInvalid() =>
        Error.Validation("offers_invalid", "Send every variant of the version once.", "variants");

    public static Error BrandNotEligible() =>
        Error.Conflict("listing_brand_not_eligible", "The brand is not approved for this category now.");

    public static Error TermRetired() =>
        Error.Conflict("listing_term_retired", "A term of this version was retired. Refuse it so that the brand corrects it.");
}
