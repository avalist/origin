using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Infrastructure;
using Origin.Modules.Content.Infrastructure.Cms;

namespace Origin.Modules.Content.Features.Shared;

/// <summary>The content of the current version. <c>Version</c> is 0 before the first save.</summary>
internal sealed record StorefrontDraft(int Version, StorefrontContent Content);

internal static class StorefrontDrafts
{
    public static async Task<Result<StorefrontDraft>> ReadDraftAsync(
        this ContentDbContext context, CmsClient cms, Guid brandId, CancellationToken cancellationToken)
    {
        var current = await (
            from storefront in context.Storefronts
            join version in context.Versions
                on new { storefront.BrandId, Id = storefront.CurrentVersionId }
                equals new { version.BrandId, Id = (Guid?)version.Id }
            where storefront.BrandId == brandId
            select version).AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        if (current is null)
            return new StorefrontDraft(0, StorefrontContent.Empty);
        var read = await cms.ReadAsync(brandId, current.CmsVersionId, current.ContentHash, cancellationToken);
        return read.Map(content => new StorefrontDraft(current.Number, content));
    }
}
