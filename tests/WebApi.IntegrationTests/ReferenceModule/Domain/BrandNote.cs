namespace Origin.WebApi.IntegrationTests.ReferenceModule.Domain;

/// <summary>Stand-in for data that a brand owns. Its key starts with the brand.</summary>
internal sealed class BrandNote
{
    public Guid BrandId { get; init; }
    public Guid Id { get; init; }
    public required string Text { get; init; }
}
