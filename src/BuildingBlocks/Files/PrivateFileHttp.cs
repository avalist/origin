using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using Origin.BuildingBlocks.Results;
using IHttpResult = Microsoft.AspNetCore.Http.IResult;

namespace Origin.BuildingBlocks.Files;

/// <summary>How endpoints receive and send private files.</summary>
public static class PrivateFileHttp
{
    /// <summary>
    /// Lets an endpoint take a file as its request body. The server also counts the framing of a body without a
    /// declared length, so its limit is higher and <see cref="ReadPrivateFileAsync"/> decides. The same method refuses
    /// other content types, so that every wrong file gets the same answer.
    /// </summary>
    public static TBuilder AcceptsPrivateFile<TBuilder>(this TBuilder endpoint) where TBuilder : IEndpointConventionBuilder =>
        endpoint.WithMetadata(
            new RequestSizeLimitAttribute(PrivateFile.MaxSize + (1024 * 1024)),
            new AcceptsMetadata(["*/*"], typeof(Stream)));

    /// <summary>Reads and checks the request body. A file that is too large becomes a 413 problem.</summary>
    public static async Task<Result<PrivateFile>> ReadPrivateFileAsync(this HttpRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.ContentLength > PrivateFile.MaxSize)
            throw TooLarge();

        using var buffer = new MemoryStream();
        var part = new byte[81920];
        int read;
        while ((read = await request.Body.ReadAsync(part, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + read > PrivateFile.MaxSize)
                throw TooLarge();
            await buffer.WriteAsync(part.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
        }

        return PrivateFile.Check(buffer.GetBuffer().AsMemory(0, (int)buffer.Length), request.ContentType);
    }

    /// <summary>
    /// Reads a form with one JPEG or PNG named <c>file</c>, a confirmation named <c>rightsConfirmed</c>, and exactly
    /// the other fields that the caller names, once each. The caller checks their values.
    /// </summary>
    public static async Task<Result<(PrivateFile Image, IFormCollection Form)>> ReadImageFormAsync(
        this HttpRequest request, CancellationToken cancellationToken, params string[] otherFields)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(otherFields);
        if (!request.HasFormContentType)
            return FileErrors.ImageInvalid;
        IFormCollection form;
        try
        {
            form = await request.ReadFormAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidDataException)
        {
            return FileErrors.ImageInvalid;
        }

        if (form["rightsConfirmed"].Count != 1 || !bool.TryParse(form["rightsConfirmed"], out var rights) || !rights)
            return FileErrors.RightsRequired;
        if (form.Count != otherFields.Length + 1 || otherFields.Any(field => form[field].Count != 1)
            || form.Files.Count != 1 || form.Files["file"] is not { } file)
            return FileErrors.ImageInvalid;
        if (file.Length > PrivateFile.MaxSize)
            throw TooLarge();
        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        var result = PrivateFile.Check(buffer.GetBuffer().AsMemory(0, (int)buffer.Length), file.ContentType);
        return result.TryGetValue(out var image) && image.ContentType is FileTypes.Png or FileTypes.Jpeg
            ? (image, form)
            : FileErrors.ImageInvalid;
    }

    /// <summary>Sends a stored image that a page can show and no cache keeps, and disposes the stream.</summary>
    public static IHttpResult Image(Stream content, string contentType) => new ImageResult(content, contentType);

    /// <summary>
    /// Sends a stored file as a download that a browser neither shows, runs nor caches, and disposes the stream.
    /// The name must be generated, never one that a user entered.
    /// </summary>
    public static IHttpResult Download(Stream content, string contentType, string nameWithoutExtension) =>
        new DownloadResult(content, contentType, $"{nameWithoutExtension}.{FileTypes.Extension(contentType)}");

    // The same exception that the server throws, so both limits give the same answer.
    private static BadHttpRequestException TooLarge() => new("The file is too large.", StatusCodes.Status413PayloadTooLarge);

    private sealed class ImageResult(Stream content, string contentType) : IHttpResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            httpContext.Response.Headers.CacheControl = "private, no-store";
            httpContext.Response.Headers.XContentTypeOptions = "nosniff";
            return TypedResults.Stream(content, contentType).ExecuteAsync(httpContext);
        }
    }

    private sealed class DownloadResult(Stream content, string contentType, string fileName) : IHttpResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            var headers = httpContext.Response.Headers;
            headers.CacheControl = "no-store";
            headers.XContentTypeOptions = "nosniff";
            headers.ContentSecurityPolicy = "sandbox";
            return TypedResults.Stream(content, contentType, fileName).ExecuteAsync(httpContext);
        }
    }
}
