using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Origin.BuildingBlocks.Files.S3;

namespace Origin.BuildingBlocks.Files;

public static class PrivateFileExtensions
{
    /// <summary>Adds <see cref="IPrivateFileStore"/>. Without settings the host starts and the store is unavailable.</summary>
    public static IServiceCollection AddPrivateFiles(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddOptions<S3Options>().Bind(configuration.GetSection(S3Options.Section)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<S3Options>, S3OptionsValidator>();
        return services.AddSingleton<IPrivateFileStore, S3FileStore>();
    }
}
