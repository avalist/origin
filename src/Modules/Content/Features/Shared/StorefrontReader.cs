using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Infrastructure;

namespace Origin.Modules.Content.Features.Shared;

/// <summary>The content of the current version. <c>Version</c> is 0 before the first save.</summary>
internal sealed record StorefrontDraft(int Version, StorefrontContent Content);

internal sealed partial class StorefrontReader(ContentDbContext context, ILogger<StorefrontReader> logger)
{
    /// <summary>Fails if the stored content is not what was saved. Then no part of it is returned.</summary>
    public async Task<Result<StorefrontDraft>> ReadDraftAsync(Guid brandId, CancellationToken cancellationToken)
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
        if (current.Read() is { } content)
            return new StorefrontDraft(current.Number, content);

        LogMismatch(logger, brandId);
        return ContentError.ContentInvalid();
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The stored content of storefront {BrandId} does not match its record")]
    private static partial void LogMismatch(ILogger logger, Guid brandId);
}
