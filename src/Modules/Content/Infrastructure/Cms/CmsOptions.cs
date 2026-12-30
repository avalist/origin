using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Origin.Modules.Content.Infrastructure.Cms;

/// <summary>Where the CMS is. Without both settings the host starts, and storefront content is unavailable.</summary>
internal sealed class CmsOptions
{
    public const string Section = "Cms";

    public string Endpoint { get; set; } = "";
    public string Key { get; set; } = "";
}

internal sealed class CmsOptionsValidator(IHostEnvironment environment) : IValidateOptions<CmsOptions>
{
    /// <summary>Never repeats a value, because one of them is a secret.</summary>
    public ValidateOptionsResult Validate(string? name, CmsOptions options)
    {
        var hasEndpoint = !string.IsNullOrWhiteSpace(options.Endpoint);
        if (hasEndpoint == string.IsNullOrWhiteSpace(options.Key))
            return ValidateOptionsResult.Fail($"{CmsOptions.Section}: Endpoint and Key belong together.");
        if (!hasEndpoint)
            return ValidateOptionsResult.Success;
        if (!Uri.TryCreate(options.Endpoint, UriKind.Absolute, out var endpoint)
            || (endpoint.Scheme != Uri.UriSchemeHttps && endpoint.Scheme != Uri.UriSchemeHttp))
            return ValidateOptionsResult.Fail($"{CmsOptions.Section}: Endpoint must be a web address.");
        return endpoint.Scheme == Uri.UriSchemeHttps || environment.IsDevelopment()
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"{CmsOptions.Section}: Endpoint must use HTTPS.");
    }
}
