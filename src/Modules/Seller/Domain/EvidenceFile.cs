namespace Origin.Modules.Seller.Domain;

internal static class EvidenceFileState
{
    public const string Uploading = "uploading";
    public const string Stored = "stored";
    public const string Removed = "removed";

    public static IReadOnlyList<string> All { get; } = [Uploading, Stored, Removed];
}

/// <summary>
/// A private file of a brand. The row is saved before the object, so an upload that was cut off stays visible. The
/// original file name is not kept.
/// </summary>
internal sealed class EvidenceFile
{
    public const int KeyLength = 64;

    public Guid Id { get; init; }
    public Guid BrandId { get; init; }

    /// <summary>Random. Never leaves the server.</summary>
    public required string ObjectKey { get; init; }

    public required string ContentType { get; init; }
    public int Size { get; init; }
    public required byte[] Sha256 { get; init; }
    public string State { get; init; } = EvidenceFileState.Uploading;
    public Guid AccountId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Null if the upload never finished, also after the file was removed.</summary>
    public DateTimeOffset? StoredAt { get; init; }

    public DateTimeOffset? RemovedAt { get; init; }
}
