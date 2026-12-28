using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Operations.Domain;

internal static class StageError
{
    public static Error Unknown() => Error.NotFound("activity_unknown", "The activity does not exist");

    public static Error BrandUnknown() => Error.NotFound("brand_unknown", "The brand does not exist");

    /// <summary>Someone else changed it, or it is no longer in a state that this change applies to.</summary>
    public static Error Changed() => Error.Conflict("stage_changed", "The activity has changed. Check it and try again");
}
