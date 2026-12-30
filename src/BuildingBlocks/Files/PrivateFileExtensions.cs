using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Files.S3;

namespace Origin.BuildingBlocks.Files;

public static class PrivateFileExtensions
{
    private const string EvidenceBucket = "Files:EvidenceBucket";

    public const string ProductImages = "ProductImages";
    public const string StorefrontImages = "StorefrontImages";

    public static IServiceCollection AddProductImages(this IServiceCollection services, IConfiguration configuration) =>
        services.AddImages(configuration, ProductImages, EvidenceBucket);

    public static IServiceCollection AddStorefrontImages(this IServiceCollection services, IConfiguration configuration) =>
        services.AddImages(configuration, StorefrontImages, EvidenceBucket, $"{ProductImages}:Bucket");

    /// <summary>
    /// Adds a store with its own login. It stays unavailable unless the settings of the other buckets are known and
    /// name different ones.
    /// </summary>
    private static IServiceCollection AddImages(
        this IServiceCollection services, IConfiguration configuration, string name, params string[] otherBuckets)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return services.AddKeyedSingleton<IPrivateFileStore>(name, (provider, _) =>
        {
            var section = configuration.GetSection(name);
            var options = new S3Options
            {
                Endpoint = section["Endpoint"] ?? "",
                EvidenceBucket = section["Bucket"] ?? "",
                AccessKey = section["AccessKey"] ?? "",
                SecretKey = section["SecretKey"] ?? ""
            };
            if (!options.IsComplete
                || otherBuckets.Select(key => configuration[key]).Any(other => string.IsNullOrWhiteSpace(other)
                    || string.Equals(options.EvidenceBucket.Trim(), other.Trim(), StringComparison.OrdinalIgnoreCase))
                || Uri.CheckHostName(options.EvidenceBucket) != UriHostNameType.Dns
                || new S3OptionsValidator(provider.GetRequiredService<Microsoft.Extensions.Hosting.IHostEnvironment>())
                    .Validate(name, options).Failed)
                options = new S3Options();
            return new S3FileStore(Options.Create(options), provider.GetRequiredService<ILogger<S3FileStore>>());
        });
    }

    /// <summary>Adds <see cref="IPrivateFileStore"/>. Without settings the host starts and the store is unavailable.</summary>
    public static IServiceCollection AddPrivateFiles(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddOptions<S3Options>().Bind(configuration.GetSection(S3Options.Section)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<S3Options>, S3OptionsValidator>();
        return services.AddSingleton<IPrivateFileStore, S3FileStore>();
    }
}
