using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Content.Domain;

internal static class ContentError
{
    public static Error BlockInvalid(string field) =>
        Error.Validation("block_invalid", "This part of the content is not valid.", field);

    public static Error BlockLimit(string field, string message) => Error.Validation("block_limit", message, field);

    public static Error ScopeDenied() =>
        Error.Forbidden("storefront_scope_denied", "The brand needs a valid approval.");

    /// <summary>The save is based on an older version.</summary>
    public static Error Changed() => Error.Conflict("storefront_changed", "The storefront has changed. Load it again.");

    public static Error SaveIdReused() =>
        Error.Conflict("save_id_reused", "This save ID belongs to other content. Use a new one.");

    /// <summary>Also for one that does not exist or belongs to another brand.</summary>
    public static Error NotAvailable(StorefrontReference reference) => reference.Kind == StorefrontReference.Product
        ? Error.Validation("product_not_available", "Choose an approved product.", reference.Field)
        : Error.Validation("channel_not_available", "Choose a verified channel.", reference.Field);

    /// <summary>Also for an image of another brand or one that was removed.</summary>
    public static Error ImageUnknown() => Error.NotFound("image_unknown", "This image was not found.");

    public static Error ImageInUse() =>
        Error.Conflict("image_in_use", "The draft uses this image. Save the draft without it first.");

    public static Error ImageLimit() =>
        Error.Conflict("image_limit", $"The library can have up to {StorefrontImage.Limit} images.");

    public static Error Empty() =>
        Error.Validation("storefront_empty", "Add at least one block before publishing.", "version");

    /// <summary>The draft holds an image, product or channel that does not qualify now. The preview names them.</summary>
    public static Error ReferenceInvalid() =>
        Error.Conflict("storefront_reference_invalid", "The draft uses something that is no longer available. Check the preview.");

    public static Error CmsUnavailable() =>
        Error.Unavailable("cms_unavailable", "Storefront content is not available right now.");

    /// <summary>The CMS does not hold the content that was recorded.</summary>
    public static Error CmsContentInvalid() =>
        Error.Unavailable("cms_content_invalid", "The saved storefront content could not be verified.");
}
