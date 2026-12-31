using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Infrastructure;

namespace Origin.Modules.Content.Features.Shared;

/// <param name="Version">Send it with the next save. 0 before the first one.</param>
/// <param name="PublicName">The name that an operator approved.</param>
/// <param name="Palettes">The codes that can be chosen.</param>
/// <param name="Templates">The codes that can be chosen.</param>
/// <param name="PublicationStatus">Of the newest request to publish, or null if there was none.</param>
/// <param name="PublicationFailure">Why the newest request failed, or null if it did not.</param>
/// <param name="AcknowledgedVersion">The last version that the worker acknowledged. Not permission to show it.</param>
/// <param name="IsRestricted">Whether an operator hides the storefront, which publishing does not change.</param>
internal sealed record StorefrontResponse(int Version, StorefrontContent Content, string PublicName,
    IReadOnlyList<string> Palettes, IReadOnlyList<string> Templates, string? PublicationStatus, string? PublicationFailure,
    int? AcknowledgedVersion, bool IsRestricted)
{
    public static async Task<StorefrontResponse> CreateAsync(ContentDbContext context, Guid brandId,
        VerifiedBrand brand, int version, StorefrontContent content, bool isRestricted,
        CancellationToken cancellationToken)
    {
        var newest = await context.Publications.Where(row => row.BrandId == brandId)
            .OrderByDescending(row => row.Generation).Select(row => new { row.Status, row.FailureCode })
            .FirstOrDefaultAsync(cancellationToken);
        var acknowledged = await (
            from storefront in context.Storefronts
            join publication in context.Publications
                on new { storefront.BrandId, Id = storefront.AcknowledgedPublicationId }
                equals new { publication.BrandId, Id = (Guid?)publication.Id }
            join row in context.Versions
                on new { publication.BrandId, Id = publication.VersionId } equals new { row.BrandId, row.Id }
            where storefront.BrandId == brandId
            select (int?)row.Number).SingleOrDefaultAsync(cancellationToken);
        return new(version, content, brand.Facts.PublicName, StorefrontContent.Palettes, StorefrontContent.Templates,
            newest?.Status, newest?.FailureCode, acknowledged, isRestricted);
    }
}
