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

    public static IReadOnlyList<string> All { get; } = 
        [AuditRead, StageRead, StageManage, WorkRead, WorkReplay, NoticeRead, BrandRead, BrandManage];

    /// <summary>The claim type that carries a held permission.</summary>
    public const string ClaimType = "origin:permission";

    public static string Policy(string permission) => $"permission:{permission}";
}
