using System.Net;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Origin.Modules.Notification.Infrastructure.Email.Smtp;

internal enum SmtpTls
{
    /// <summary>Starts without encryption and must switch to it before anything is sent.</summary>
    StartTls,

    /// <summary>Encrypted from the first byte.</summary>
    Implicit,

    /// <summary>Accepted only in Development.</summary>
    None
}

internal sealed class SmtpOptions
{
    public const string Provider = "smtp";
    public const string Section = "Email:Smtp";

    /// <summary>Shorter than the time limit of a handler, so that the result can still be saved.</summary>
    public static readonly TimeSpan LongestSend = TimeSpan.FromSeconds(20);

    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public SmtpTls Tls { get; set; } = SmtpTls.StartTls;
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string SenderAddress { get; set; } = "";

    /// <summary>
    /// The host name that emails show as their origin. Without it, MailKit would use the name of this machine.
    /// </summary>
    public string SendingHost { get; set; } = "";

    /// <summary>The time for one attempt, from connecting to the answer.</summary>
    public TimeSpan SendTimeout { get; set; } = LongestSend;
}

internal sealed class SmtpOptionsValidator(IOptions<EmailOptions> email, IHostEnvironment environment)
    : IValidateOptions<SmtpOptions>
{
    public ValidateOptionsResult Validate(string? name, SmtpOptions options)
    {
        if (email.Value.Provider != SmtpOptions.Provider)
            return ValidateOptionsResult.Skip;

        return Problem(options, environment.IsDevelopment()) is { } problem
            ? ValidateOptionsResult.Fail($"{SmtpOptions.Section}: {problem}")
            : ValidateOptionsResult.Success;
    }

    /// <summary>Never repeats a value, because one of them is the password.</summary>
    private static string? Problem(SmtpOptions options, bool isDevelopment)
    {
        if (options.Port is < 1 or > 65535 || Uri.CheckHostName(options.Host) == UriHostNameType.Unknown)
            return "Host and Port must name a mail server.";
        if (!MimeKit.MailboxAddress.TryParse(options.SenderAddress, out _))
            return "SenderAddress must be an email address.";
        if (Uri.CheckHostName(options.SendingHost) != UriHostNameType.Dns)
            return "SendingHost must be a host name.";
        if (options.SendTimeout <= TimeSpan.Zero || options.SendTimeout > SmtpOptions.LongestSend)
            return "SendTimeout must be positive and at most 20 seconds.";
        if (string.IsNullOrEmpty(options.UserName) != string.IsNullOrEmpty(options.Password))
            return "UserName and Password belong together.";
        // A developer's computer must never send email to a real server.
        if (isDevelopment)
            return IsLoopback(options.Host) ? null : "Development accepts only a mail server on this computer.";
        if (options.Tls == SmtpTls.None)
            return "Tls is required.";
        return string.IsNullOrEmpty(options.UserName) ? "UserName and Password are required." : null;
    }

    private static bool IsLoopback(string host) =>
        host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
        || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));
}
