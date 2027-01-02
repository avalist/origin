namespace Origin.Modules.Identity.Domain;

/// <summary>The sign-in providers, by the name that the API and the database use.</summary>
internal static class ConsumerProvider
{
    public const string Google = "google";
    public const string Line = "line";
    public const string Facebook = "facebook";
    public const string Microsoft = "microsoft";

    /// <summary>In the order in which people see them.</summary>
    public static IReadOnlyList<string> All { get; } = [Line, Facebook, Google, Microsoft];
}
