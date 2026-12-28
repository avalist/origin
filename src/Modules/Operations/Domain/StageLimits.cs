namespace Origin.Modules.Operations.Domain;

/// <summary>The longest text each field takes, for both validation and storage.</summary>
internal static class StageLimits
{
    public const int Reason = 300;
    public const int AlternateChannel = 300;
    public const int EvidenceReference = 300;
    public const int FounderName = 128;
    public const int PolicyVersion = 64;
}
