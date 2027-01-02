using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Campaigns.Domain;

internal static class SeasonError
{
    public static Error Unknown() => Error.NotFound("season_unknown", "This season was not found.");

    public static Error Changed() => Error.Conflict("season_changed", "The season has changed. Load it again.");

    public static Error StateInvalid() =>
        Error.Conflict("season_state_invalid", "The state or the days of the season do not allow this.");

    public static Error Overlap() => Error.Conflict("season_overlap", "Another season has one of these days.");

    public static Error DaysFixed() =>
        Error.Conflict("season_days_fixed", "A product was approved, so the days can no longer change.");

    public static Error LimitTooLow() => Error.Conflict("season_limit_too_low", "More products than this are approved.");

    public static Error Full() => Error.Conflict("season_full", "As many products are approved as the season allows.");

    public static Error Closed() => Error.Conflict("season_closed", "The season takes no new requests, or it is over.");

    public static Error NameInvalid() => Error.Validation("season_name_invalid",
        $"Use one line of {SeasonContent.MinName} to {SeasonContent.MaxName} characters.", "name");

    public static Error TextInvalid() => Error.Validation("season_text_invalid",
        $"Use one paragraph of {SeasonContent.MinText} to {SeasonContent.MaxText} characters.", "text");

    public static Error FirstDayInvalid() => Error.Validation("season_days_invalid",
        $"Start tomorrow or later, and at most {SeasonContent.LongestWait} days from today.", "firstDay");

    public static Error LastDayInvalid() => Error.Validation("season_days_invalid",
        $"A season lasts {SeasonContent.ShortestPeriod} to {SeasonContent.LongestPeriod} days and cannot be moved to end before today.", "lastDay");

    public static Error RequestDayInvalid() => Error.Validation("season_request_day_invalid",
        "Choose today or later, and at most the last day of the season.", "lastRequestDay");

    public static Error LimitInvalid() => Error.Validation("season_limit_invalid",
        $"Allow {SeasonContent.MinProducts} to {SeasonContent.MaxProducts} products.", "productLimit");
}
