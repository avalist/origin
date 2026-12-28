using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Origin.Modules.Notification.Infrastructure.Email;

internal sealed class EmailOptions
{
    public const string Section = "Email";

    /// <summary>The name of a registered <see cref="IEmailSender"/>. Email is off without one.</summary>
    public string? Provider { get; set; }
}

/// <summary>The provider that the configuration selects.</summary>
internal sealed class EmailProvider(IServiceProvider services, IOptions<EmailOptions> options)
{
    public bool IsOn => !string.IsNullOrWhiteSpace(options.Value.Provider);

    public IEmailSender? Sender => IsOn ? services.GetRequiredKeyedService<IEmailSender>(options.Value.Provider) : null;
}

/// <summary>Stops the process at startup, because a wrong name would otherwise fail every email later.</summary>
internal sealed class EmailOptionsValidator(IServiceProviderIsKeyedService services) : IValidateOptions<EmailOptions>
{
    public ValidateOptionsResult Validate(string? name, EmailOptions options) =>
        string.IsNullOrWhiteSpace(options.Provider) || services.IsKeyedService(typeof(IEmailSender), options.Provider)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"{EmailOptions.Section}:{nameof(EmailOptions.Provider)} is not the name of an email provider.");
}
