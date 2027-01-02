using Origin.Modules.Campaigns.Domain;

namespace Origin.Modules.Campaigns.Features.Shared;

/// <summary>The fields that the two bodies for saving a season share. One that is left out is refused with its own code.</summary>
internal interface ISeasonContentInput
{
    string? Name { get; }
    string? Text { get; }
    DateOnly? FirstDay { get; }
    DateOnly? LastDay { get; }
    DateOnly? LastRequestDay { get; }
    int? ProductLimit { get; }
}

internal static class SeasonContentInputExtensions
{
    public static SeasonContent ToContent(this ISeasonContentInput input) =>
        new(input.Name, input.Text, input.FirstDay, input.LastDay, input.LastRequestDay, input.ProductLimit);
}
