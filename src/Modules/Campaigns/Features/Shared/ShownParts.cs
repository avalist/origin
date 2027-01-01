using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Campaigns.Domain;

namespace Origin.Modules.Campaigns.Features.Shared;

/// <summary>A product that visitors can see in lists now.</summary>
/// <param name="RevisionId">The published version that the other facts come from.</param>
/// <param name="Taste">The code of the main taste, such as <c>bright</c>.</param>
/// <param name="Notes">The tasting notes.</param>
internal sealed record ShownProduct(
    Guid Id, Guid RevisionId, string Title, string Category, string Taste, string? Notes);

/// <summary>What visitors can see now of the things that a campaign names.</summary>
/// <param name="Image">Null if the campaign names none, or visitors cannot see it.</param>
internal sealed record ShownCampaign(
    bool IsBrandShown, IReadOnlyList<ShownProduct> Products, PublicStorefrontImage? Image)
{
    /// <summary>Names the fields that are to blame, unless it is the brand.</summary>
    public Result Check(CampaignContent content)
    {
        var hidden = new List<Error>();
        if (content.ProductIds.Any(id => Products.All(product => product.Id != id)))
            hidden.Add(CampaignError.ProductsInvalid("Choose products that visitors can see now."));
        if (content.ImageId is not null && Image is null)
            hidden.Add(CampaignError.ImageInvalid("Choose an image that the published storefront shows."));
        if (hidden.Count == 0)
            return Result.Success();
        return IsBrandShown ? Result.Failure(hidden.Prepend(CampaignError.NotShowable())) : CampaignError.NotShowable();
    }
}

/// <summary>
/// The one answer to what a campaign can show, for choosing, sending and deciding, so that they cannot differ. Ask every
/// time and never cache it, because an operator or the brand can hide something at any moment.
/// </summary>
internal sealed class ShownParts(IActivityGate gate, IShopAddresses addresses, IVerifiedBrands brands,
    IPublishedProducts products, IPublicStorefronts storefronts)
{
    private const int PageSize = 100;

    public async Task<ShownCampaign> FindAsync(Guid brandId, CampaignContent content, CancellationToken cancellationToken)
    {
        if (!await IsBrandShownAsync(brandId, cancellationToken))
            return new ShownCampaign(IsBrandShown: false, [], null);

        var image = content.ImageId is { } id
            ? (await storefronts.ListImagesAsync(brandId, cancellationToken)).FirstOrDefault(row => row.Id == id)
            : null;
        var found = await products.FindAsync(brandId, content.ProductIds, cancellationToken);
        return new ShownCampaign(IsBrandShown: true, await InListsAsync(brandId, found, cancellationToken), image);
    }

    /// <summary>Everything that the brand can choose from.</summary>
    public async Task<(IReadOnlyList<ShownProduct> Products, IReadOnlyList<PublicStorefrontImage> Images)> ListAsync(
        Guid brandId, CancellationToken cancellationToken)
    {
        if (!await IsBrandShownAsync(brandId, cancellationToken))
            return ([], []);

        var shown = new List<ShownProduct>();
        IReadOnlyList<PublishedProduct> page;
        var offset = 0;
        do
        {
            page = await products.ListAsync(brandId, offset, PageSize, cancellationToken);
            shown.AddRange(await InListsAsync(brandId, page, cancellationToken));
            offset += PageSize;
        }
        while (page.Count == PageSize);
        return (shown, await storefronts.ListImagesAsync(brandId, cancellationToken));
    }

    private async Task<bool> IsBrandShownAsync(Guid brandId, CancellationToken cancellationToken) =>
        (await gate.CheckAsync(Activity.PublicPublishing, brandId, cancellationToken)).IsSuccess
        && await addresses.FindSlugAsync(brandId, cancellationToken) is not null
        && await brands.FindAsync(brandId, cancellationToken) is not null;

    /// <summary>Cards leave out products whose sizes are all discontinued. Keeps the order.</summary>
    private async Task<IReadOnlyList<ShownProduct>> InListsAsync(
        Guid brandId, IReadOnlyList<PublishedProduct> published, CancellationToken cancellationToken)
    {
        var cards = (await products.FindCardsAsync(brandId, [.. published.Select(row => row.Id)], cancellationToken))
            .Select(card => card.Id).ToHashSet();
        return [.. published.Where(row => row.HasCover && cards.Contains(row.Id))
            .Select(row => new ShownProduct(row.Id, row.RevisionId, row.Title, row.Category, row.PrimaryTaste, row.Notes))];
    }
}
