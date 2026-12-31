using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using IHttpResult = Microsoft.AspNetCore.Http.IResult;

namespace Origin.Modules.Content.Features.StorefrontImages;

internal sealed record StorefrontImageForm(IFormFile File, bool RightsConfirmed);

internal static class StorefrontImageEndpoints
{
    private const string Path = "/images";
    private const string Item = Path + "/{imageId:guid}";

    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(Path, async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ListStorefrontImages(), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<StorefrontLibraryResponse>()
            .WithName("ListStorefrontImages").WithTags("Brand");

        endpoints.MapPost(Path, async (HttpRequest request, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new UploadStorefrontImage(token => ReadAsync(request, token)), cancellationToken))
                    .ToHttpResult(image => TypedResults.Created($"/api/v1/brand/storefront/images/{image.Id}", image)))
            .WithMetadata(new RequestSizeLimitAttribute(PrivateFile.MaxSize + (1024 * 1024)))
            .Accepts<StorefrontImageForm>("multipart/form-data")
            .Produces<UploadedStorefrontImage>(StatusCodes.Status201Created)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict,
                StatusCodes.Status413PayloadTooLarge, StatusCodes.Status503ServiceUnavailable)
            .WithName("UploadStorefrontImage").WithTags("Brand");

        endpoints.MapGet(Item, async (Guid imageId, ISender sender, CancellationToken cancellationToken) =>
                Send(await sender.Send(new OpenStorefrontImage(imageId), cancellationToken)))
            .Produces<Stream>(StatusCodes.Status200OK, "image/jpeg", "image/png")
            .ProducesProblems(StatusCodes.Status404NotFound, StatusCodes.Status503ServiceUnavailable)
            .WithName("OpenStorefrontImage").WithTags("Brand");

        endpoints.MapDelete(Item, async (Guid imageId, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new RemoveStorefrontImage(imageId), cancellationToken))
                    .ToHttpResult(() => TypedResults.NoContent()))
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("RemoveStorefrontImage").WithTags("Brand");
    }

    public static IHttpResult Send(Result<StorefrontImageContent> result) =>
        result.ToHttpResult(image => PrivateFileHttp.Image(image.Content, image.ContentType));

    private static async Task<Result<PrivateFile>> ReadAsync(HttpRequest request, CancellationToken cancellationToken) =>
        (await request.ReadImageFormAsync(cancellationToken)).Map(form => form.Image);
}
