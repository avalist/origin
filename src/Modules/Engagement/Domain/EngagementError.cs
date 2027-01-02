using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Engagement.Domain;

internal static class EngagementError
{
    public static Error SavedLimit() => Error.Conflict("saved_limit", "The account has saved as much as it can. Remove something first.");
}
