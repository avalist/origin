using Origin.Modules.Campaigns.Domain;

namespace Origin.Modules.Campaigns.Features.Shared;

/// <summary>
/// What keeps a waiting request from being approved now, or an approved campaign from being shown on its days. <c>Code</c> is
/// <c>product_not_shown</c> or <c>product_changed</c> with its <c>ProductId</c>, <c>image_not_shown</c>,
/// <c>brand_not_shown</c> or <c>first_day_passed</c>. Only an approved campaign can have <c>product_changed</c>, and only a
/// waiting request <c>first_day_passed</c>. Apart from <c>product_changed</c> each also prevents an approval.
/// </summary>
internal sealed record CampaignProblem(string Code, Guid? ProductId = null)
{
    public const string ProductNotShown = "product_not_shown";
    public const string ProductChanged = "product_changed";

    /// <summary>
    /// The one answer for the page of the request, for the approval and for visitors, so that they cannot differ. An
    /// approved campaign without problems is shown on its days while the brand is allowed to have campaigns.
    /// </summary>
    public static IReadOnlyList<CampaignProblem> Find(Campaign campaign, ShownCampaign shown, DateTimeOffset now)
    {
        var problems = new List<CampaignProblem>();
        if (shown.IsBrandShown)
        {
            foreach (var id in campaign.ReadContent().ProductIds)
            {
                if (shown.Products.FirstOrDefault(product => product.Id == id) is not { } product)
                    problems.Add(new CampaignProblem(ProductNotShown, id));
                else if (campaign.IsOutdatedBy(id, product.RevisionId))
                    problems.Add(new CampaignProblem(ProductChanged, id));
            }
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
