using Origin.Modules.Campaigns.Domain;

namespace Origin.Modules.Campaigns.Features.Shared;

/// <summary>The fields that the two bodies for saving share. One that is left out is empty.</summary>
internal interface ICampaignContentInput
{
    Guid[]? ProductIds { get; }
    string? Text { get; }
    Guid? ImageId { get; }
    DateOnly? FirstDay { get; }
    int? Days { get; }
}

internal static class CampaignContentInputExtensions
{
    public static CampaignContent ToContent(this ICampaignContentInput input) =>
        new(input.ProductIds ?? [], input.Text, input.ImageId, input.FirstDay, input.Days);
}
