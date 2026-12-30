namespace Origin.Modules.Notification.Domain;

/// <summary>
/// Tells one operator about one event. It keeps the facts and the template version instead of the text, so it reads
/// the same after a template changes.
/// </summary>
internal sealed record Notice
{
    public required Guid Id { get; init; }
    public required Guid EventId { get; init; }
    public required Guid AccountId { get; init; }
    public required string TemplateKey { get; init; }
    public required int TemplateVersion { get; init; }

    /// <summary>The code of the activity.</summary>
    public required string Activity { get; init; }

    public required bool IsForOneBrand { get; init; }

    /// <summary>The brand to review. The text does not name it. Null if there is nothing to review.</summary>
    public Guid? BrandId { get; init; }

    /// <summary>The product of that brand to review. Null if the review is not about a product.</summary>
    public Guid? ProductId { get; init; }

    /// <summary>When the change happened, not when this row was added.</summary>
    public required DateTimeOffset OccurredAt { get; init; }

    public DateTimeOffset? ReadAt { get; init; }
}
