using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class ShopAddressError
{
    public static Error Invalid() => Error.Validation(
        "shop_slug_invalid",
        $"Use {ShopSlug.ShortestLength} to {ShopSlug.LongestLength} letters a-z, digits and single hyphens inside, with at least one letter.",
        "slug");

    public static Error Reserved() =>
        Error.Validation("shop_slug_reserved", "This address is reserved. Choose another one.", "slug");

    public static Error Taken() => Error.Conflict("shop_slug_taken", "Another brand has this address");

    public static Error Fixed() => Error.Conflict("shop_slug_fixed", "The address was already chosen and cannot be changed");
}
