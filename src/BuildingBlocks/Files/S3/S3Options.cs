using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Origin.BuildingBlocks.Files.S3;

internal sealed class S3Options
{
    public const string Section = "Files";

    public string Endpoint { get; set; } = "";
    public string EvidenceBucket { get; set; } = "";
    public string AccessKey { get; set; } = "";
    public string SecretKey { get; set; } = "";

    public bool IsConfigured => Values.Any(value => !string.IsNullOrWhiteSpace(value));

    public bool IsComplete => Values.All(value => !string.IsNullOrWhiteSpace(value));

    private string[] Values => [Endpoint, EvidenceBucket, AccessKey, SecretKey];
}

internal sealed class S3OptionsValidator(IHostEnvironment environment) : IValidateOptions<S3Options>
{
    public ValidateOptionsResult Validate(string? name, S3Options options)
    {
        if (!options.IsConfigured)
            return ValidateOptionsResult.Success;

        return Problem(options, environment.IsDevelopment()) is { } problem
            ? ValidateOptionsResult.Fail($"{S3Options.Section}: {problem}")
            : ValidateOptionsResult.Success;
    }

    /// <summary>Never repeats a value, because one of them is a secret.</summary>
    private static string? Problem(S3Options options, bool isDevelopment)
    {
        if (!options.IsComplete)
            return "Endpoint, EvidenceBucket, AccessKey and SecretKey belong together.";
        if (!Uri.TryCreate(options.Endpoint, UriKind.Absolute, out var endpoint)
            || (endpoint.Scheme != Uri.UriSchemeHttps && endpoint.Scheme != Uri.UriSchemeHttp))
            return "Endpoint must be a web address.";
        return endpoint.Scheme == Uri.UriSchemeHttps || isDevelopment ? null : "Endpoint must use HTTPS.";
    }
}
