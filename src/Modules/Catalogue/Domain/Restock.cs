namespace Origin.Modules.Catalogue.Domain;

/// <summary>A product was back in stock at this moment. Nobody writes, changes or deletes one.</summary>
internal sealed record Restock(Guid Id, Guid BrandId, Guid ProductId, DateTimeOffset OccurredAt)
{
    /// <summary>How long the product must have been missing.</summary>
    public static readonly TimeSpan ShortestAbsence = TimeSpan.FromHours(24);

    /// <summary>The time between two for one product. One that comes too early is not recorded later.</summary>
    public static readonly TimeSpan ShortestInterval = TimeSpan.FromDays(7);
}
