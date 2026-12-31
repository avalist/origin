using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Brands;

/// <summary>What a public page says about the brand. The channels are separate, because each page has its own rule.</summary>
/// <param name="CheckedAt">When the operator approved these facts.</param>
public sealed record PublicSeller(
    string PublicName, string LegalName, IReadOnlyList<string> Categories, IReadOnlyList<string> Roles,
    string District, string Province, PublicBrandAddress? Address, string? PublicEmail, string? PublicPhone,
    DateTimeOffset CheckedAt)
{
    public static PublicSeller From(PublicBrandFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return new(facts.PublicName, facts.LegalName, facts.Categories, facts.Roles, facts.District, facts.Province,
            facts.Address, facts.PublicEmail, facts.PublicPhone, facts.CheckedAt);
    }
}

/// <summary>
/// A channel on a public page. It has no address, because the visitor goes through our redirect, which checks again.
/// </summary>
/// <param name="Type">The same as in <see cref="PublicBrandChannel"/>.</param>
/// <param name="Host">Where the channel leads to, for the text of the link.</param>
public sealed record PublicChannelLink(Guid Id, string Type, string Host)
{
    public static PublicChannelLink From(PublicBrandChannel channel)
    {
        ArgumentNullException.ThrowIfNull(channel);
        return new(channel.Id, channel.Type, new Uri(channel.Address).IdnHost);
    }
}

public static class PublicPageError
{
    /// <summary>The only refusal of a public page, so that nobody can tell a hidden one from one that never was.</summary>
    public static Error Unknown() => Error.NotFound("page_unknown", "This page was not found.");
}
