using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Campaigns.Domain;

internal static class CampaignError
{
    /// <summary>The same for a campaign of another brand.</summary>
    public static Error Unknown() => Error.NotFound("campaign_unknown", "This campaign was not found.");

    /// <summary>Also for a picture that visitors cannot see now.</summary>
    public static Error PictureUnknown() => Error.NotFound("image_unknown", "This image was not found.");

    public static Error Changed() => Error.Conflict("campaign_changed", "The campaign has changed. Load it again.");

    public static Error StateInvalid() =>
        Error.Conflict("campaign_state_invalid", "The state of the campaign does not allow this.");

    public static Error Limit() =>
        Error.Conflict("campaign_limit", "The brand has as many campaigns waiting or approved as it can have.");

    public static Error DraftLimit() =>
        Error.Conflict("campaign_draft_limit", $"A brand can have up to {Campaign.DraftLimit} requests that were never sent.");

    public static Error NotShowable() =>
        Error.Conflict("campaign_not_showable", "Visitors cannot see everything in this campaign now.");

    public static Error SeasonInvalid() =>
        Error.Validation("campaign_season_invalid", "Choose a season for this type, and for no other.", "seasonId");

    public static Error SeasonTaken() =>
        Error.Conflict("campaign_season_taken", "The brand has a request for this season already.");

    public static Error Incomplete() => Error.Conflict("campaign_incomplete", "Complete the campaign before sending it.");

    public static Error TypeInvalid() => Error.Validation("campaign_type_invalid", "Choose one of the types.", "type");

    public static Error ProductsInvalid(string message) =>
        Error.Validation("campaign_products_invalid", message, "productIds");

    public static Error ImageInvalid(string message) => Error.Validation("campaign_image_invalid", message, "imageId");

    public static Error TextInvalid(string message) => Error.Validation("campaign_text_invalid", message, "text");

    public static Error DaysInvalid(string message) => Error.Validation("campaign_days_invalid", message, "firstDay");

    public static Error PeriodInvalid() =>
        Error.Validation("campaign_period_invalid", "Choose one of the periods for this type.", "days");
}
