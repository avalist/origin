using System.Security.Cryptography;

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

    /// <summary>The API stops storing an object this long after it saved the row.</summary>
    public static readonly TimeSpan UploadTime = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Until this long after the row was saved, a file that was never marked as stored may still be uploading, so its
    /// object is not deleted yet. An object that arrived after its deletion would stay for good. This is well above
    /// <see cref="UploadTime"/> because the API and the worker can have different clocks.
    /// </summary>
    public static readonly TimeSpan UploadIsOver = TimeSpan.FromMinutes(5);

    public Guid Id { get; init; }
    public Guid BrandId { get; init; }

    /// <summary>Random. Never leaves the server.</summary>
    public required string ObjectKey { get; init; }

    public required string ContentType { get; init; }
    public int Size { get; init; }
    public required byte[] Sha256 { get; init; }
    public string State { get; private set; } = EvidenceFileState.Uploading;
    public Guid AccountId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Null if the upload never finished, also after the file was removed.</summary>
    public DateTimeOffset? StoredAt { get; private set; }

    public DateTimeOffset? RemovedAt { get; private set; }

    public static EvidenceFile Uploading(
        Guid brandId, Guid accountId, string contentType, ReadOnlySpan<byte> content, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        BrandId = brandId,
        ObjectKey = RandomNumberGenerator.GetHexString(KeyLength, lowercase: true),
        ContentType = contentType,
        Size = content.Length,
        Sha256 = SHA256.HashData(content),
        AccountId = accountId,
        CreatedAt = now
    };

    /// <summary>Check first whether the file was removed while it uploaded.</summary>
    public void FinishUpload(DateTimeOffset now)
    {
        if (State != EvidenceFileState.Uploading)
            throw new InvalidOperationException("Only a running upload can finish.");

        State = EvidenceFileState.Stored;
        StoredAt = now;
    }

    public void Remove(DateTimeOffset now)
    {
        State = EvidenceFileState.Removed;
        RemovedAt = now;
    }

    /// <summary>Whether an upload could still store the object of this file.</summary>
    public bool MayStillUpload(DateTimeOffset now) => StoredAt is null && now < CreatedAt + UploadIsOver;
}
