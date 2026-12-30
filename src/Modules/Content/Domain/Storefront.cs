using System.Security.Cryptography;

namespace Origin.Modules.Content.Domain;

/// <summary>The one storefront of a brand. Its content is in the CMS.</summary>
internal sealed class Storefront
{
    public required Guid BrandId { get; init; }

    /// <summary>The CMS document that holds every version of the content.</summary>
    public Guid? DocumentId { get; private set; }

    /// <summary>The number of the current version. 0 before the first save.</summary>
    public int Version { get; private set; }
    public Guid? CurrentVersionId { get; private set; }

    /// <summary>The last publication that the worker acknowledged. A restriction never clears it.</summary>
    public Guid? AcknowledgedPublicationId { get; init; }

    /// <summary>The generation of the newest publication request.</summary>
    public int PublicationGeneration { get; init; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Makes content that the CMS has stored the current version.</summary>
    public StorefrontVersion Record(
        Guid documentId, Guid cmsVersionId, Guid saveId, string contentHash, int schemaVersion, Guid savedBy, DateTimeOffset now)
    {
        var version = new StorefrontVersion(BrandId, Guid.CreateVersion7(now), Version + 1, cmsVersionId, saveId, contentHash,
            schemaVersion, savedBy, now);
        DocumentId = documentId;
        Version = version.Number;
        CurrentVersionId = version.Id;
        UpdatedAt = now;
        return version;
    }
}

/// <summary>Names one exact version in the CMS. It never changes.</summary>
internal sealed record StorefrontVersion(Guid BrandId, Guid Id, int Number, Guid CmsVersionId, Guid SaveId,
    string ContentHash, int SchemaVersion, Guid SavedBy, DateTimeOffset SavedAt);

internal sealed record VersionImage(Guid BrandId, Guid VersionId, Guid ImageId);

internal enum ImageState
{
    Pending,
    Active,

    /// <summary>No longer in the library, but used by a requested version. The stored file must stay.</summary>
    Detached,

    /// <summary>Gone from the library. The stored file is deleted.</summary>
    Removed
}

/// <summary>An image in the library of a brand. The bytes behind its ID never change.</summary>
internal sealed class StorefrontImage
{
    /// <summary>Uploads that have not finished count as well.</summary>
    public const int Limit = 30;
    public static readonly TimeSpan UploadTimeout = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan ReservationLifetime = TimeSpan.FromMinutes(5);

    public required Guid BrandId { get; init; }
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public string ObjectKey { get; init; } = RandomNumberGenerator.GetHexString(64, lowercase: true);
    public required string ContentType { get; init; }
    public Guid RightsConfirmedBy { get; init; }
    public DateTimeOffset RightsConfirmedAt { get; init; }
    public ImageState State { get; set; }
}

internal static class PublicationStatus
{
    public const string Pending = "pending";
    public const string Acknowledged = "acknowledged";
    public const string Superseded = "superseded";
    public const string Failed = "failed";
}

/// <summary>A request to publish one version.</summary>
internal sealed class Publication
{
    public required Guid BrandId { get; init; }
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid VersionId { get; init; }
    public required int Generation { get; init; }
    public string Status { get; init; } = PublicationStatus.Pending;
    public required Guid RequestedBy { get; init; }
    public required DateTimeOffset RequestedAt { get; init; }
    public DateTimeOffset? FinishedAt { get; init; }
    public string? FailureCode { get; init; }
}
