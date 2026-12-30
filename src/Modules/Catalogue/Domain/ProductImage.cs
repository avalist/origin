using System.Security.Cryptography;

namespace Origin.Modules.Catalogue.Domain;

internal enum ImageState
{
    Pending,
    Active,

    /// <summary>No longer on the draft, but part of a submitted version. The stored file must stay.</summary>
    Detached,

    /// <summary>Gone from the draft. The stored file is deleted.</summary>
    Removed
}

internal sealed class ProductImage
{
    public const int Limit = 10;
    public static readonly TimeSpan UploadTimeout = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan ReservationLifetime = TimeSpan.FromMinutes(5);

    public Guid BrandId { get; init; }
    public Guid ProductId { get; init; }
    public Guid Id { get; init; } = Guid.NewGuid();
    public string ObjectKey { get; init; } = RandomNumberGenerator.GetHexString(64, lowercase: true);
    public required string ContentType { get; init; }
    public Guid RightsConfirmedBy { get; init; }
    public DateTimeOffset RightsConfirmedAt { get; init; }
    public ImageState State { get; set; }
    public int Position { get; set; }
}
