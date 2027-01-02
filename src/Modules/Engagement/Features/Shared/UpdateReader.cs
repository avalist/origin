using Origin.BuildingBlocks.Brands;
using Origin.Modules.Engagement.Domain;

namespace Origin.Modules.Engagement.Features.Shared;

/// <param name="ProductTitle">Null without a product, and if the product is not published now.</param>
/// <param name="EditedAt">Null if it is as it was first published.</param>
/// <param name="IsHidden">An operator hides it. Editing does not change that.</param>
/// <param name="Version">Send it back with an edit.</param>
internal sealed record UpdateResponse(Guid Id, string Text, Guid? ProductId, string? ProductTitle,
    DateTimeOffset PublishedAt, DateTimeOffset? EditedAt, bool IsHidden, int Version);

/// <summary>Describes updates to the brand that wrote them and to operators. Followers never get this.</summary>
internal sealed class UpdateReader(IPublishedProducts products, IRestrictions restrictions)
{
    public async Task<IReadOnlyList<UpdateResponse>> DescribeAsync(
        Guid brandId, IReadOnlyCollection<BrandUpdate> updates, CancellationToken cancellationToken)
    {
        if (updates.Count == 0)
            return [];
        var named = updates.Select(row => row.ProductId).OfType<Guid>().Distinct().ToList();
        var titles = (await products.FindAsync(brandId, named, cancellationToken))
            .ToDictionary(product => product.Id, product => product.Title);
        var hidden = (await restrictions.FindAsync(brandId, cancellationToken)).HiddenUpdates;
        return
        [
            .. updates.Select(row => new UpdateResponse(row.Id, row.Text, row.ProductId,
                row.ProductId is { } id ? titles.GetValueOrDefault(id) : null,
                row.PublishedAt, row.EditedAt, hidden.Contains(row.Id), row.Version))
        ];
    }
}
