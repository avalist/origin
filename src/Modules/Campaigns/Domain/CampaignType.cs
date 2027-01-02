namespace Origin.Modules.Campaigns.Domain;

/// <summary>What an owner can ask for. The codes are permanent.</summary>
/// <param name="Periods">The numbers of days to choose from, shortest first. Empty if a season decides the days.</param>
/// <param name="HasStory">Whether it also shows an image and a text.</param>
internal sealed record CampaignType(string Code, int MaxProducts, IReadOnlyList<int> Periods, bool HasStory = false)
{
    public static readonly CampaignType ProductLaunch = new("product_launch", 1, [7]);
    public static readonly CampaignType FeaturedProduct = new("featured_product", 1, [7, 14]);
    public static readonly CampaignType BrandSpotlight = new("brand_spotlight", 2, [7, 14], HasStory: true);

    /// <summary>Joins a <see cref="Season"/>, which decides its days.</summary>
    public static readonly CampaignType SeasonalCollection = new("seasonal_collection", 1, []);

    public static IReadOnlyList<CampaignType> All { get; } =
        [ProductLaunch, FeaturedProduct, BrandSpotlight, SeasonalCollection];

    public static int LongestPeriod { get; } =
        All.SelectMany(type => type.Periods).Append(SeasonContent.LongestPeriod).Max();

    public bool IsSeasonal => Periods.Count == 0;

    public static CampaignType? Find(string? code) => All.FirstOrDefault(type => type.Code == code);
}
