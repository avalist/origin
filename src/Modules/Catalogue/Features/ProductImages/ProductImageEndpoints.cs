using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using IHttpResult = Microsoft.AspNetCore.Http.IResult;

namespace Origin.Modules.Catalogue.Features.ProductImages;

internal sealed record ImageForm(IFormFile File, bool RightsConfirmed, int Version);

internal static class ProductImageEndpoints
{
    private const string Path = "/{id:guid}/images";
    private const string Item = Path + "/{imageId:guid}";

    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(Path, async (Guid id, HttpRequest request, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new UploadProductImage(id, token => ReadAsync(request, token)), cancellationToken))
                    .ToHttpResult(TypedResults.Ok))
            .WithMetadata(new RequestSizeLimitAttribute(PrivateFile.MaxSize + (1024 * 1024)))
            .Accepts<ImageForm>("multipart/form-data")
            .Produces<ImageChange>()
            .ProducesProblems(400, 404, 409, 413, 503)
            .WithName("UploadProductImage").WithTags("Brand");

        endpoints.MapGet(Item, async (Guid id, Guid imageId, ISender sender, CancellationToken cancellationToken) =>
                Send(await sender.Send(new OpenImage(id, imageId), cancellationToken)))
            .Produces<Stream>(200, "image/jpeg", "image/png")
            .ProducesProblems(404, 503)
            .WithName("OpenProductImage").WithTags("Brand");

        endpoints.MapGet("/{id:guid}/revisions/{revisionId:guid}/images/{imageId:guid}", async (Guid id, Guid revisionId,
                Guid imageId, ISender sender, CancellationToken cancellationToken) =>
                Send(await sender.Send(new OpenImage(id, imageId, revisionId), cancellationToken)))
            .Produces<Stream>(200, "image/jpeg", "image/png")
            .ProducesProblems(404, 503)
            .WithName("OpenListingImage").WithTags("Brand");

        endpoints.MapDelete(Item, async (Guid id, Guid imageId, int version, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new DeleteImage(id, imageId, version), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<ImageChange>()
            .ProducesProblems(400, 404, 409)
            .WithName("DeleteProductImage").WithTags("Brand");
    }

    /// <summary>Images are private, for operators as well.</summary>
    public static IHttpResult Send(Result<ImageContent> result) =>
        result.ToHttpResult(image => PrivateFileHttp.Image(image.Content, image.ContentType));

    private static async Task<Result<ImageUpload>> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        var read = await request.ReadImageFormAsync(cancellationToken, "version");
        if (!read.TryGetValue(out var upload))
            return read.Errors[0];
        if (!int.TryParse(upload.Form["version"], out var version) || version <= 0)
            return Error.Validation("product_version_invalid", "Send the current version.", "version");
        return new ImageUpload(version, upload.Image);
    }
}
