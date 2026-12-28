using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class BrandError
{
    public static Error Unknown() => Error.NotFound("brand_unknown", "The brand does not exist");

    public static Error Changed() => Error.Conflict("brand_changed", "The brand has changed. Check it and try again");
}
