using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Campaigns.Domain;

/// <summary>What the owner fills in. Unfinished work can be saved, so what is missing is told by <see cref="Missing"/>.</summary>
/// <param name="ProductIds">In the order in which they are shown.</param>
internal sealed record CampaignContent(
    IReadOnlyList<Guid> ProductIds, string? Text, Guid? ImageId, DateOnly? FirstDay, int? Days)
{
    public const int MinText = 20;
    public const int MaxText = 200;

    /// <summary>Without spaces around the text, and with the period if the type has only one.</summary>
    public CampaignContent For(CampaignType type) => this with
    {
        Text = string.IsNullOrWhiteSpace(Text) ? null : Text.Trim(),
        Days = Days ?? (type.Periods.Count == 1 ? type.Periods[0] : null)
    };

    /// <summary>Everything that keeps the content from being saved, apart from what visitors can see now.</summary>
    public IEnumerable<Error> Check(CampaignType type, CampaignSettings settings, DateTimeOffset now)
    {
        if (ProductIds.Count > type.MaxProducts || ProductIds.Distinct().Count() != ProductIds.Count)
            yield return CampaignError.ProductsInvalid($"Choose at most {type.MaxProducts}, each once.");
        if (ImageId is not null && !type.HasStory)
            yield return CampaignError.ImageInvalid("This type has no image.");
        if (Text is not null && !type.HasStory)
            yield return CampaignError.TextInvalid("This type has no text.");
        else if (Text?.Length > MaxText || Text?.Any(IsControl) == true)
            yield return CampaignError.TextInvalid($"Use one paragraph of at most {MaxText} characters.");

        if (type.IsSeasonal)
        {
            if (FirstDay is not null)
                yield return CampaignError.DaysInvalid("The season decides the days.");
            if (Days is not null)
                yield return CampaignError.PeriodInvalid();
            yield break;
        }
        if (Days is { } days && !type.Periods.Contains(days))
            yield return CampaignError.PeriodInvalid();
        else if (FirstDay < CampaignSettings.EarliestFirstDay(now))
            yield return CampaignError.DaysInvalid("Start tomorrow or later.");
        else if (FirstDay > settings.LatestLastDay(now).AddDays(1 - (Days ?? type.Periods[0])))
            yield return CampaignError.DaysInvalid($"End at most {settings.BookingDays} days from today.");
    }

    /// <summary>What must still be filled in before it can be sent.</summary>
    public IEnumerable<Error> Missing(CampaignType type)
    {
        if (ProductIds.Count == 0)
            yield return CampaignError.ProductsInvalid("Choose a product.");
        if (type.HasStory && ImageId is null)
            yield return CampaignError.ImageInvalid("Choose an image.");
        if (type.HasStory && !(Text?.Length >= MinText))
            yield return CampaignError.TextInvalid($"Write at least {MinText} characters.");
        if (type.IsSeasonal)
            yield break;
        if (FirstDay is null)
            yield return CampaignError.DaysInvalid("Choose the first day.");
        if (Days is null)
            yield return CampaignError.PeriodInvalid();
    }

    /// <summary>Also the two line breaks that Unicode does not count as control characters.</summary>
    public static bool IsControl(char letter) => char.IsControl(letter) || letter is '\u2028' or '\u2029';
}
