namespace Origin.BuildingBlocks.Security;

/// <summary>The permissions that protected endpoints name. The Identity module decides who holds them.</summary>
public static class Permissions
{
    public const string AuditRead = "audit.read";
    public const string StageRead = "stage.read";
    public const string StageManage = "stage.manage";

    public static IReadOnlyList<string> All { get; } = [AuditRead, StageRead, StageManage];

    /// <summary>The claim type that carries a held permission.</summary>
    public const string ClaimType = "origin:permission";

    public static string Policy(string permission) => $"permission:{permission}";
}
