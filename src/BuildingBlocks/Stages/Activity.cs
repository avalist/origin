namespace Origin.BuildingBlocks.Stages;

/// <summary>
/// A real activity that stays off until its approval is recorded. This list is complete: an activity that is not
/// here, such as a sale, has no code and cannot be approved.
/// </summary>
public sealed class Activity
{
    public static readonly Activity BrandOnboarding = new("brand_onboarding", hasBrandScope: true);
    public static readonly Activity PublicPublishing = new("public_publishing", hasBrandScope: true);

    /// <summary>
    /// Requesting, approving and showing campaigns. Showing one also needs <see cref="PublicPublishing"/>. Stopping one
    /// always works.
    /// </summary>
    public static readonly Activity Campaigns = new("campaigns", hasBrandScope: true);
    public static readonly Activity VisitorEvents = new("visitor_events");
    public static readonly Activity ConsumerAccounts = new("consumer_accounts");
    public static readonly Activity ComplaintAccess = new("complaint_access", isCaseAccess: true);
    public static readonly Activity AppealAccess = new("appeal_access", isCaseAccess: true);

    private Activity(string code, bool hasBrandScope = false, bool isCaseAccess = false)
    {
        Code = code;
        HasBrandScope = hasBrandScope;
        IsCaseAccess = isCaseAccess;
    }

    public static IReadOnlyList<Activity> All { get; } =
        [BrandOnboarding, PublicPublishing, Campaigns, VisitorEvents, ConsumerAccounts, ComplaintAccess, AppealAccess];

    public string Code { get; }

    /// <summary>Whether one brand can be approved or paused on its own.</summary>
    public bool HasBrandScope { get; }

    /// <summary>Whether people with an open case depend on it. Pausing it needs a safe alternate channel.</summary>
    public bool IsCaseAccess { get; }

    public static Activity? Find(string? code) => All.FirstOrDefault(activity => activity.Code == code);
}
