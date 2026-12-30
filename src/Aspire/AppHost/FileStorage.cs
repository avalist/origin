using System.Text.Json;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

namespace Origin.AppHost;

/// <summary>A local server with an S3 API that holds private files. It stands in for AWS and is not a copy of it.</summary>
internal static class FileStorage
{
    public const string EvidenceBucket = "evidence";
    public const string EvidenceAccessKey = "origin-evidence";

    public const string ImageBucket = "product-images";
    public const string ImageAccessKey = "origin-images";

    public const string StorefrontImageBucket = "storefront-images";
    public const string StorefrontImageAccessKey = "origin-storefront-images";

    /// <summary>Only setup has administrative access. Each application login is bucket-specific.</summary>
    private const string SetupAccessKey = "origin-setup";

    private static readonly TimeSpan SetupLimit = TimeSpan.FromMinutes(1);

    public static IResourceBuilder<ContainerResource> AddFileStorage(
        this IDistributedApplicationBuilder builder,
        string name,
        IResourceBuilder<ParameterResource> setupSecret,
        IResourceBuilder<ParameterResource> evidenceSecret,
        IResourceBuilder<ParameterResource> imageSecret,
        IResourceBuilder<ParameterResource> storefrontImageSecret) =>
        builder.AddContainer(name, "chrislusf/seaweedfs")
            // Version 4.59, the one that was tried and accepted for this use.
            .WithImageSHA256("99e4fa17c0e5e449e75faa67957a6216b4c342f9c5ab868474c25d5f028c3aef")
            // Not "mini", which opens the internal ports on all interfaces without a password.
            .WithArgs(
                "server", "-dir=/data", "-ip=127.0.0.1", "-ip.bind=127.0.0.1", "-filer",
                "-s3", "-s3.ip.bind=0.0.0.0", "-s3.config=/etc/s3.json", "-s3.iam=false", "-s3.port.iceberg=0", "-s3.port.lance=0",
                "-master.volumeSizeLimitMB=1024",
                // The server would otherwise report anonymous statistics to its makers.
                "-master.telemetry=false")
            // The only port to publish. Port 18333 of the container also listens, and has no access checks of ours.
            .WithHttpEndpoint(targetPort: 8333, name: "http")
            .WithContainerFiles("/etc", async (_, cancellationToken) =>
            [
                new ContainerFile
                {
                    Name = "s3.json",
                    Contents = Logins(
                        await setupSecret.Resource.GetValueAsync(cancellationToken),
                        await evidenceSecret.Resource.GetValueAsync(cancellationToken),
                        await imageSecret.Resource.GetValueAsync(cancellationToken),
                        await storefrontImageSecret.Resource.GetValueAsync(cancellationToken))
                }
            ])
            .WithHttpHealthCheck("/healthz")
            // The server reports itself healthy before a bucket can be used. Whoever waits for this resource also
            // waits for this step.
            .OnResourceReady(async (files, _, cancellationToken) =>
                await CreateBucketAsync(
                    files.GetEndpoint("http").Url, await setupSecret.Resource.GetValueAsync(cancellationToken), cancellationToken));

    private static string Logins(
        string? setupSecret, string? evidenceSecret, string? imageSecret, string? storefrontImageSecret) => JsonSerializer.Serialize(new
    {
        identities = new[]
        {
            Login("setup", SetupAccessKey, setupSecret, "Admin"),
            BucketLogin("evidence", EvidenceAccessKey, evidenceSecret, EvidenceBucket),
            BucketLogin("images", ImageAccessKey, imageSecret, ImageBucket),
            BucketLogin("storefront-images", StorefrontImageAccessKey, storefrontImageSecret, StorefrontImageBucket)
        }
    });

    private static object BucketLogin(string name, string accessKey, string? secretKey, string bucket) =>
        Login(name, accessKey, secretKey, $"Read:{bucket}", $"Write:{bucket}", $"List:{bucket}");

    private static object Login(string name, string accessKey, string? secretKey, params string[] actions) =>
        new { name, credentials = new[] { new { accessKey, secretKey } }, actions };

    private static async Task CreateBucketAsync(string endpoint, string? secret, CancellationToken cancellationToken)
    {
        using var client = new AmazonS3Client(new BasicAWSCredentials(SetupAccessKey, secret), new AmazonS3Config
        {
            ServiceURL = endpoint,
            ForcePathStyle = true,
            AuthenticationRegion = "us-east-1",
            MaxErrorRetry = 0,
            Timeout = TimeSpan.FromSeconds(20)
        });

        var limit = DateTimeOffset.UtcNow + SetupLimit;
        while (true)
        {
            try
            {
                await EnsureBucketAsync(client, EvidenceBucket, cancellationToken);
                await EnsureBucketAsync(client, ImageBucket, cancellationToken);
                await EnsureBucketAsync(client, StorefrontImageBucket, cancellationToken);
                // The first write waits until the server has made room for the bucket.
                await client.PutObjectAsync(
                    new PutObjectRequest { BucketName = EvidenceBucket, Key = "setup-check", ContentBody = "ok" }, cancellationToken);
                await client.DeleteObjectAsync(EvidenceBucket, "setup-check", cancellationToken);
                return;
            }
            catch (Exception exception) when (exception is AmazonClientException or AmazonServiceException or HttpRequestException
                && DateTimeOffset.UtcNow < limit)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(300), cancellationToken);
            }
        }
    }

    private static async Task EnsureBucketAsync(AmazonS3Client client, string bucket, CancellationToken cancellationToken)
    {
        try
        {
            await client.PutBucketAsync(bucket, cancellationToken);
        }
        catch (BucketAlreadyOwnedByYouException)
        {
            // An earlier run made it in a kept volume, or an earlier attempt of this run did.
        }
    }
}
