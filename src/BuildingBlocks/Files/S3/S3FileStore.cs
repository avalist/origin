using System.Net;
using System.Runtime.InteropServices;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Files.S3;

/// <summary>
/// The only code that uses the AWS SDK. Its error messages and request addresses hold object keys, so neither reaches
/// a log or a trace.
/// </summary>
internal sealed partial class S3FileStore : IPrivateFileStore, IDisposable
{
    private readonly AmazonS3Client? _client;
    private readonly string _bucket;
    private readonly ILogger<S3FileStore> _logger;

    public S3FileStore(IOptions<S3Options> options, ILogger<S3FileStore> logger)
    {
        var settings = options.Value;
        _bucket = settings.EvidenceBucket;
        _logger = logger;
        if (settings.IsConfigured)
        {
            _client = new AmazonS3Client(new BasicAWSCredentials(settings.AccessKey, settings.SecretKey), new AmazonS3Config
            {
                ServiceURL = settings.Endpoint,
                ForcePathStyle = true,
                AuthenticationRegion = "us-east-1",
                MaxErrorRetry = 1,
                HttpClientFactory = new UntracedHttpClientFactory()
            });
        }
    }

    public async Task<Result> PutAsync(string key, PrivateFile file, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(file);
        var result = await SendAsync("put", async client =>
        {
            using var content = ToStream(file.Content);
            return await client.PutObjectAsync(new PutObjectRequest
            {
                BucketName = _bucket,
                Key = key,
                InputStream = content,
                ContentType = file.ContentType
            }, cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
        return ToResult(result);
    }

    public async Task<Result<Stream>> OpenAsync(string key, CancellationToken cancellationToken)
    {
        var result = await SendAsync("open", client => client.GetObjectAsync(_bucket, key, cancellationToken), cancellationToken)
            .ConfigureAwait(false);
        // Disposing this stream also disposes the response.
        return result.Map(response => response.ResponseStream);
    }

    public async Task<Result> DeleteAsync(string key, CancellationToken cancellationToken) =>
        ToResult(await SendAsync("delete", client => client.DeleteObjectAsync(_bucket, key, cancellationToken), cancellationToken)
            .ConfigureAwait(false));

    public void Dispose() => _client?.Dispose();

    private async Task<Result<TResponse>> SendAsync<TResponse>(
        string operation, Func<AmazonS3Client, Task<TResponse>> send, CancellationToken cancellationToken)
    {
        if (_client is null)
            return FileErrors.Unavailable;

        try
        {
            return await send(_client).ConfigureAwait(false);
        }
        // A timeout of the client also arrives as a cancellation, but not as the caller's.
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested
            && exception is AmazonClientException or AmazonServiceException or HttpRequestException or IOException or OperationCanceledException)
        {
            var failure = exception as AmazonServiceException;
            LogFailure(_logger, operation, exception.GetType().Name, failure?.StatusCode, failure?.ErrorCode);
            return FileErrors.Unavailable;
        }
    }

    private static Result ToResult<TResponse>(Result<TResponse> result) =>
        result.Match(_ => Result.Success(), errors => Result.Failure(errors));

    /// <summary>Reads the memory in place, because a copy of every upload would double its memory.</summary>
    private static MemoryStream ToStream(ReadOnlyMemory<byte> content) =>
        MemoryMarshal.TryGetArray(content, out var array)
            ? new MemoryStream(array.Array!, array.Offset, array.Count, writable: false)
            : new MemoryStream(content.ToArray(), writable: false);

    [LoggerMessage(Level = LogLevel.Warning, Message = "File storage failed to {Operation}: {ExceptionType}, status {StatusCode}, code {ErrorCode}")]
    private static partial void LogFailure(
        ILogger logger, string operation, string exceptionType, HttpStatusCode? statusCode, string? errorCode);

    private sealed class UntracedHttpClientFactory : HttpClientFactory
    {
        public override HttpClient CreateHttpClient(IClientConfig clientConfig) =>
            new(new SocketsHttpHandler
            {
                // Without a propagator, .NET creates no spans for these requests. They would hold the object key.
                ActivityHeadersPropagator = null,
                AllowAutoRedirect = false,
                UseCookies = false,
                ConnectTimeout = TimeSpan.FromSeconds(5)
            })
            {
                // One attempt, including sending the file. The SDK does not apply its own limit to a client it did not make.
                Timeout = TimeSpan.FromSeconds(25)
            };
    }
}
