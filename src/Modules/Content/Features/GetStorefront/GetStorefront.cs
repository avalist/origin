using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Content.Features.Shared;
using Origin.Modules.Content.Infrastructure;

namespace Origin.Modules.Content.Features.GetStorefront;

internal sealed record GetStorefrontQuery : IQuery<Result<StorefrontResponse>>;

internal sealed class GetStorefrontHandler(ContentDbContext context, StorefrontAccess access, StorefrontReader reader)
    : IQueryHandler<GetStorefrontQuery, Result<StorefrontResponse>>
{
    public async Task<Result<StorefrontResponse>> Handle(GetStorefrontQuery request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckAsync(cancellationToken);
        if (!allowed.TryGetValue(out var brand))
            return allowed.Errors[0];

        var read = await reader.ReadDraftAsync(access.BrandId, cancellationToken);
        if (!read.TryGetValue(out var draft))
            return read.Errors[0];
        return await StorefrontResponse.CreateAsync(context, access.BrandId, brand, draft.Version, draft.Content,
            await access.IsRestrictedAsync(cancellationToken), cancellationToken);
    }
}

internal static class GetStorefrontEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/draft", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetStorefrontQuery(), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<StorefrontResponse>()
            .ProducesProblems(StatusCodes.Status503ServiceUnavailable)
            .WithName("GetStorefrontDraft")
            .WithTags("Brand");
}
