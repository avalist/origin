using Origin.Modules.Campaigns.Domain;

namespace Origin.Modules.Campaigns.Features.Shared;

/// <summary>
/// What keeps a waiting request from being approved now. <c>Code</c> is <c>product_not_shown</c> with its
/// <c>ProductId</c>, <c>image_not_shown</c>, <c>brand_not_shown</c> or <c>first_day_passed</c>.
/// </summary>
internal sealed record CampaignProblem(string Code, Guid? ProductId = null)
{
    /// <summary>The one answer for the page of the request and for the approval, so that they cannot differ.</summary>
    public static IReadOnlyList<CampaignProblem> Find(Campaign campaign, ShownCampaign shown, DateTimeOffset now)
    {
        var problems = new List<CampaignProblem>();
        if (shown.IsBrandShown)
        {
            problems.AddRange(campaign.ReadContent().ProductIds
                .Where(id => shown.Products.All(product => product.Id != id))
                .Select(id => new CampaignProblem("product_not_shown", id)));
            if (campaign.ImageId is not null && shown.Image is null)
                problems.Add(new CampaignProblem("image_not_shown"));
        }
        else
        {
            // Nothing else can be said, because nothing of a hidden brand is shown.
            problems.Add(new CampaignProblem("brand_not_shown"));
        }
        if (campaign.HasFirstDayPassed(now))
            problems.Add(new CampaignProblem("first_day_passed"));
        return problems;
    }
}
