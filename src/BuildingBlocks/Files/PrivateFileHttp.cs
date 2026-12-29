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
    /// Sends a stored file as a download that a browser neither shows, runs nor caches, and disposes the stream.
    /// The name must be generated, never one that a user entered.
    /// </summary>
    public static IHttpResult Download(Stream content, string contentType, string nameWithoutExtension) =>
        new DownloadResult(content, contentType, $"{nameWithoutExtension}.{FileTypes.Extension(contentType)}");

    // The same exception that the server throws, so both limits give the same answer.
    private static BadHttpRequestException TooLarge() => new("The file is too large.", StatusCodes.Status413PayloadTooLarge);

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
