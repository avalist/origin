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

        endpoints.MapGet(Item, async (Guid id, Guid imageId, HttpResponse response, ISender sender, CancellationToken cancellationToken) =>
                Send(await sender.Send(new OpenImage(id, imageId), cancellationToken), response))
            .Produces<Stream>(200, "image/jpeg", "image/png")
            .ProducesProblems(404, 503)
            .WithName("OpenProductImage").WithTags("Brand");

        endpoints.MapGet("/{id:guid}/revisions/{revisionId:guid}/images/{imageId:guid}", async (Guid id, Guid revisionId,
                Guid imageId, HttpResponse response, ISender sender, CancellationToken cancellationToken) =>
                Send(await sender.Send(new OpenImage(id, imageId, revisionId), cancellationToken), response))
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
    public static IHttpResult Send(Result<ImageContent> result, HttpResponse response) => result.ToHttpResult(image =>
    {
        response.Headers.CacheControl = "private, no-store";
        response.Headers.XContentTypeOptions = "nosniff";
        return TypedResults.Stream(image.Content, image.ContentType);
    });

    private static async Task<Result<ImageUpload>> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (!request.HasFormContentType)
            return InvalidFile();
        IFormCollection form;
        try
        {
            form = await request.ReadFormAsync(cancellationToken);
        }
        catch (InvalidDataException)
        {
            return InvalidFile();
        }
        if (form["rightsConfirmed"].Count != 1 || !bool.TryParse(form["rightsConfirmed"], out var rights) || !rights)
            return Error.Validation("rights_required", "Confirm the rights to use this image.", "rightsConfirmed");
        if (form["version"].Count != 1 || !int.TryParse(form["version"], out var version) || version <= 0)
            return Error.Validation("product_version_invalid", "Send the current version.", "version");
        if (form.Count != 2 || form.Files.Count != 1 || form.Files["file"] is not { } file)
            return InvalidFile();
        if (file.Length > PrivateFile.MaxSize)
            throw new BadHttpRequestException("The image is too large.", StatusCodes.Status413PayloadTooLarge);
        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, cancellationToken);
        var result = PrivateFile.Check(buffer.GetBuffer().AsMemory(0, (int)buffer.Length), file.ContentType);
        if (!result.TryGetValue(out var content) || content.ContentType is not ("image/png" or "image/jpeg"))
            return InvalidFile();
        return new ImageUpload(version, content);
    }

    private static Error InvalidFile() =>
        Error.Validation("image_invalid", "Send one valid JPEG or PNG image.", "file");
}
