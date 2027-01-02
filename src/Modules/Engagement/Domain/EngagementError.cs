using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Engagement.Domain;

internal static class EngagementError
{
    public static Error SavedLimit() => Error.Conflict("saved_limit", "The account has saved as much as it can. Remove something first.");

    /// <summary>Also for a brand that an operator hides.</summary>
    public static Error ScopeDenied() => Error.Forbidden("update_scope_denied", "The brand needs a valid approval.");

    public static Error AddressRequired() =>
        Error.Conflict("shop_address_required", "The owner must choose the shop address before publishing.");

    /// <summary>The same for an unknown product, one of another brand and one that is not published now.</summary>
    public static Error ProductInvalid() =>
        Error.Validation("update_product_invalid", "Choose a published product.", "productId");

    public static Error UpdateLimit() =>
        Error.Conflict("update_limit", $"A brand can write {BrandUpdate.DailyLimit} updates on one day. Deleted ones count.");

    public static Error UpdateChanged() => Error.Conflict("update_changed", "The update has changed. Load it again.");

    /// <summary>The same for an unknown update, a deleted one and one of another brand.</summary>
    public static Error UpdateUnknown() => Error.NotFound("update_unknown", "The update does not exist.");
}
