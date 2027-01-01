namespace Origin.BuildingBlocks.Security;

/// <summary>The permissions that protected endpoints name. The Identity module decides who holds them.</summary>
public static class Permissions
{
    public const string AuditRead = "audit.read";
    public const string StageRead = "stage.read";
    public const string StageManage = "stage.manage";
    public const string WorkRead = "work.read";
    public const string WorkReplay = "work.replay";
    public const string NoticeRead = "notice.read";
    public const string BrandRead = "brand.read";
    public const string BrandManage = "brand.manage";
    public const string VerificationRead = "verification.read";
    public const string VerificationDecide = "verification.decide";

    public const string TaxonomyManage = "taxonomy.manage";

    /// <summary>Reads what brands published about their products, also what is hidden. Never a draft.</summary>
    public const string ListingRead = "listing.read";
    public const string ListingDecide = "listing.decide";

    /// <summary>Reads the campaigns that brands sent, and decides them.</summary>
    public const string CampaignDecide = "campaign.decide";

    /// <summary>Warns a brand, hides it, a product or its storefront, and shows them again.</summary>
    public const string EnforcementManage = "enforcement.manage";

    /// <summary>Opens the documents of a brand, which can hold personal data.</summary>
    public const string EvidenceRead = "evidence.read";

    public static IReadOnlyList<string> All { get; } = 
        [AuditRead, StageRead, StageManage, WorkRead, WorkReplay, NoticeRead, BrandRead, BrandManage, VerificationRead,
            VerificationDecide, EvidenceRead, TaxonomyManage, ListingRead, ListingDecide,
            CampaignDecide, EnforcementManage];

    /// <summary>The claim type that carries a held permission.</summary>
    public const string ClaimType = "origin:permission";

    public static string Policy(string permission) => $"permission:{permission}";
}
