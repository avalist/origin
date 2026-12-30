using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Features.Shared;
using Origin.Modules.Content.Infrastructure;
using Origin.Modules.Content.Infrastructure.Cms;

namespace Origin.Modules.Content.Features.GetStorefront;

internal sealed record GetStorefrontQuery : IQuery<Result<StorefrontResponse>>;

internal sealed class GetStorefrontHandler(ContentDbContext context, StorefrontAccess access, CmsClient cms)
    : IQueryHandler<GetStorefrontQuery, Result<StorefrontResponse>>
{
    public async Task<Result<StorefrontResponse>> Handle(GetStorefrontQuery request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckAsync(cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];

        var current = await (
            from storefront in context.Storefronts
            join version in context.Versions
                on new { storefront.BrandId, Id = storefront.CurrentVersionId }
                equals new { version.BrandId, Id = (Guid?)version.Id }
            where storefront.BrandId == access.BrandId
            select version).AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        var content = StorefrontContent.Empty;
        if (current is not null)
        {
            var read = await cms.ReadAsync(access.BrandId, current.CmsVersionId, current.ContentHash, cancellationToken);
            if (!read.TryGetValue(out content))
                return read.Errors[0];
        }

        return await StorefrontResponse.CreateAsync(context, access.BrandId, current?.Number ?? 0, content, cancellationToken);
    }
}

internal static class GetStorefrontEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetStorefrontQuery(), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<StorefrontResponse>()
            .ProducesProblems(StatusCodes.Status503ServiceUnavailable)
            .WithName("GetStorefront")
            .WithTags("Brand");
}
