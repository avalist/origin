namespace Origin.Modules.Identity.Domain;

/// <summary>A provider account that signs in to a consumer account.</summary>
internal sealed class ConsumerLogin
{
    public required string Provider { get; init; }

    /// <summary>The user ID at the provider.</summary>
    public required string Subject { get; init; }

    public required Guid ConsumerId { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}
