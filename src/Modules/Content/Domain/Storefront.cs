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
    public Guid? AcknowledgedPublicationId { get; private set; }

    /// <summary>The generation of the newest publication request.</summary>
    public int PublicationGeneration { get; private set; }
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

    /// <summary>Asks for the current version to be published. The caller ends a request that is still waiting first.</summary>
    public Publication Request(Guid requestedBy, DateTimeOffset now) => new()
    {
        BrandId = BrandId,
        Id = Guid.CreateVersion7(now),
        VersionId = CurrentVersionId ?? throw new InvalidOperationException("The storefront has no version."),
        Generation = ++PublicationGeneration,
        RequestedBy = requestedBy,
        RequestedAt = now
    };

    /// <summary>
    /// Decides about a request from what the worker found. Only the newest request that still waits can change.
    /// </summary>
    /// <param name="publication">The request, read under the lock of this storefront.</param>
    /// <param name="version">The version that it names.</param>
    /// <param name="refusal">Why the brand may not publish now, or null.</param>
    /// <param name="stored">What the CMS holds for the version, or null if it has no such content of the brand.</param>
    /// <param name="now">The time of the decision.</param>
    /// <returns>False if nothing changed.</returns>
    public bool Decide(
        Publication publication, StorefrontVersion version, string? refusal, StoredContent? stored, DateTimeOffset now)
    {
        if (!publication.IsWaiting || publication.Generation != PublicationGeneration)
            return false;

        var matches = stored is not null && stored.BrandId == BrandId && version.BrandId == BrandId
            && version.Id == publication.VersionId && stored.ContentHash == version.ContentHash;
        var failure = refusal ?? (matches ? null : PublicationFailure.ContentInvalid);
        // The event that ends an overdue request can be late as well.
        if (now >= publication.RequestedAt + Publication.Deadline)
            failure = PublicationFailure.NotAcknowledged;
        if (failure is not null)
            return publication.Fail(failure, now);

        publication.Acknowledge(now);
        AcknowledgedPublicationId = publication.Id;
        return true;
    }
}

/// <summary>Names one exact version in the CMS. It never changes.</summary>
internal sealed record StorefrontVersion(Guid BrandId, Guid Id, int Number, Guid CmsVersionId, Guid SaveId,
    string ContentHash, int SchemaVersion, Guid SavedBy, DateTimeOffset SavedAt);

/// <summary>Whose content the CMS holds under a version ID, and its fingerprint. Null if it cannot be read as content.</summary>
internal sealed record StoredContent(Guid? BrandId, string? ContentHash);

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

/// <summary>Why a request failed. The codes are stored.</summary>
internal static class PublicationFailure
{
    public const string ActivityUnavailable = "activity_unavailable";
    public const string ScopeDenied = "storefront_scope_denied";
    public const string ContentInvalid = "cms_content_invalid";
    public const string NotAcknowledged = "not_acknowledged";
}

/// <summary>A request to publish one version. Once it has ended, it never changes again.</summary>
internal sealed class Publication
{
    /// <summary>A request that is not acknowledged by then fails.</summary>
    public static readonly TimeSpan Deadline = TimeSpan.FromHours(2);

    public required Guid BrandId { get; init; }
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid VersionId { get; init; }
    public required int Generation { get; init; }
    public string Status { get; private set; } = PublicationStatus.Pending;
    public required Guid RequestedBy { get; init; }
    public required DateTimeOffset RequestedAt { get; init; }
    public DateTimeOffset? FinishedAt { get; private set; }
    public string? FailureCode { get; private set; }
    public bool IsWaiting => Status == PublicationStatus.Pending;

    /// <summary>A newer request takes its place.</summary>
    public bool Supersede(DateTimeOffset now) => End(PublicationStatus.Superseded, null, now);

    public bool Acknowledge(DateTimeOffset now) => End(PublicationStatus.Acknowledged, null, now);

    public bool Fail(string code, DateTimeOffset now) => End(PublicationStatus.Failed, code, now);

    /// <summary>False if it had already ended, and then nothing changes.</summary>
    private bool End(string status, string? failureCode, DateTimeOffset now)
    {
        if (!IsWaiting)
            return false;
        (Status, FailureCode, FinishedAt) = (status, failureCode, now);
        return true;
    }
}
