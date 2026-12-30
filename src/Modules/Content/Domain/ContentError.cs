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

    public static Error CmsUnavailable() =>
        Error.Unavailable("cms_unavailable", "Storefront content is not available right now.");

    /// <summary>The CMS does not hold the content that was recorded.</summary>
    public static Error CmsContentInvalid() =>
        Error.Unavailable("cms_content_invalid", "The saved storefront content could not be verified.");
}
