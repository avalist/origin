namespace Origin.Modules.Campaigns.Domain;

/// <summary>What an owner can ask for. The codes are permanent.</summary>
/// <param name="Periods">The numbers of days to choose from, shortest first.</param>
/// <param name="HasStory">Whether it also shows an image and a text.</param>
internal sealed record CampaignType(string Code, int MaxProducts, IReadOnlyList<int> Periods, bool HasStory = false)
{
    public static readonly CampaignType ProductLaunch = new("product_launch", 1, [7]);
    public static readonly CampaignType FeaturedProduct = new("featured_product", 1, [7, 14]);
    public static readonly CampaignType BrandSpotlight = new("brand_spotlight", 2, [7, 14], HasStory: true);

    public static IReadOnlyList<CampaignType> All { get; } = [ProductLaunch, FeaturedProduct, BrandSpotlight];

    public static int LongestPeriod { get; } = All.Max(type => type.Periods[^1]);

    public static CampaignType? Find(string? code) => All.FirstOrDefault(type => type.Code == code);
}
