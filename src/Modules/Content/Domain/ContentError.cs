using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Content.Domain;

internal static class ContentError
{
    public static Error BlockInvalid(string field) =>
        Error.Validation("block_invalid", "This part of the content is not valid.", field);

    public static Error BlockLimit(string field, string message) => Error.Validation("block_limit", message, field);

    public static Error ScopeDenied() =>
        Error.Forbidden("storefront_scope_denied", "The brand needs a valid approval.");

    /// <summary>Also for a brand that does not exist.</summary>
    public static Error NotPublished() => Error.NotFound("storefront_not_published", "No version of the storefront is published.");

    /// <summary>The save is based on an older version.</summary>
    public static Error Changed() => Error.Conflict("storefront_changed", "The storefront has changed. Load it again.");

    public static Error SaveIdReused() =>
        Error.Conflict("save_id_reused", "This save ID belongs to other content. Use a new one.");

    /// <summary>Also for one that does not exist or belongs to another brand.</summary>
    public static Error NotAvailable(StorefrontReference reference) => reference.Kind == StorefrontReference.Product
        ? Error.Validation("product_not_available", "Choose a published product.", reference.Field)
        : Error.Validation("channel_not_available", "Choose a live channel.", reference.Field);

    /// <summary>Also for an image of another brand or one that was removed.</summary>
    public static Error ImageUnknown() => Error.NotFound("image_unknown", "This image was not found.");

    public static Error ImageInUse() =>
        Error.Conflict("image_in_use", "The draft uses this image. Save the draft without it first.");

    public static Error ImageLimit() =>
        Error.Conflict("image_limit", $"The library can have up to {StorefrontImage.Limit} images.");

    public static Error Empty() =>
        Error.Validation("storefront_empty", "Show at least one part before publishing.", "version");

    /// <summary>Nobody could open the page, because the owner has not chosen the address of the shop.</summary>
    public static Error AddressRequired() =>
        Error.Conflict("shop_address_required", "The owner must choose the shop address before publishing.");

    /// <summary>A part that is shown lacks something. A hidden one may be unfinished.</summary>
    public static Error Incomplete() =>
        Error.Conflict("storefront_incomplete", "Complete or hide every unfinished part before publishing.");

    /// <summary>The draft holds an image, product or channel that does not qualify now. The preview names them.</summary>
    public static Error ReferenceInvalid() =>
        Error.Conflict("storefront_reference_invalid", "The draft uses something that is no longer available. Check the preview.");

    /// <summary>The database does not hold the content that was recorded.</summary>
    public static Error ContentInvalid() =>
        Error.Unavailable("storefront_content_invalid", "The saved storefront content could not be verified.");

    /// <summary>An earlier route cannot describe the draft, and saving through it would lose something.</summary>
    public static Error FormatNewer() =>
        Error.Conflict("storefront_format_newer", "The draft uses newer features. Load the latest version of the page.");
}
