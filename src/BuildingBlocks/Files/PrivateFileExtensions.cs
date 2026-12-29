using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Files.S3;

namespace Origin.BuildingBlocks.Files;

public static class PrivateFileExtensions
{
    public const string ProductImages = "ProductImages";

    public static IServiceCollection AddProductImages(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return services.AddKeyedSingleton<IPrivateFileStore>(ProductImages, (provider, _) =>
        {
            var section = configuration.GetSection(ProductImages);
            var options = new S3Options
            {
                Endpoint = section["Endpoint"] ?? "",
                EvidenceBucket = section["Bucket"] ?? "",
                AccessKey = section["AccessKey"] ?? "",
                SecretKey = section["SecretKey"] ?? ""
            };
            var evidence = configuration["Files:EvidenceBucket"];
            if (!options.IsComplete || string.IsNullOrWhiteSpace(evidence)
                || string.Equals(options.EvidenceBucket.Trim(), evidence.Trim(), StringComparison.OrdinalIgnoreCase)
                || Uri.CheckHostName(options.EvidenceBucket) != UriHostNameType.Dns
                || new S3OptionsValidator(provider.GetRequiredService<Microsoft.Extensions.Hosting.IHostEnvironment>())
                    .Validate(ProductImages, options).Failed)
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
