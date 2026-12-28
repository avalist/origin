using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Origin.BackgroundJobs;
using Origin.Modules.Notification;
using Origin.WebApi.IntegrationTests.Outbox;

namespace Origin.WebApi.IntegrationTests.Notification;

/// <summary>TF-13-TC08 and TC09. The worker checks its settings before it connects to anything.</summary>
public sealed class EmailSettingsTests
{
    private const string Password = "marker-password-71c2";

    [Theory]
    [InlineData("Production", "Tls=None", "Tls is required")]
    [InlineData("Production", "UserName=;Password=", "UserName and Password are required")]
    [InlineData("Production", "UserName=", "belong together")]
    [InlineData("Staging", "Tls=None", "Tls is required")]
    [InlineData("Development", "", "only a mail server on this computer")]
    [InlineData("Development", "Host=192.168.1.5", "only a mail server on this computer")]
    [InlineData("Production", "Host=", "Host and Port")]
    [InlineData("Production", "Port=0", "Host and Port")]
    [InlineData("Production", "SenderAddress=wrong", "SenderAddress")]
    [InlineData("Production", "SendingHost=", "SendingHost")]
    [InlineData("Production", "SendTimeout=00:00:21", "SendTimeout")]
    public async Task UnsafeOrIncompleteSettingsStopTheWorker(string environment, string changes, string problem)
    {
        var failure = await StartAsync(environment, "smtp", changes);

        Assert.Contains(problem, failure, StringComparison.Ordinal);
        Assert.DoesNotContain(Password, failure, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("sendgrid")]
    [InlineData("SMTP")]
    public async Task AnUnknownProviderStopsTheWorker(string provider) =>
        Assert.Contains("Email:Provider", await StartAsync("Production", provider, ""), StringComparison.Ordinal);

    [Theory]
    [InlineData("Production", "smtp", "")]
    [InlineData("Production", "smtp", "Tls=Implicit;Port=465")]
    [InlineData("Development", "smtp", "Host=localhost;Tls=None;UserName=;Password=")]
    [InlineData("Development", "smtp", "Host=127.0.0.1;Tls=None;UserName=;Password=")]
    [InlineData("Development", "smtp", "Host=::1;Tls=None;UserName=;Password=")]
    [InlineData("Production", "", "Host=;Tls=None;UserName=;Password=")]
    public async Task CompleteSettingsOrNoProviderAreAccepted(string environment, string provider, string changes) =>
        Assert.Equal("", await StartAsync(environment, provider, changes));

    /// <summary>The problem that stopped the worker, or nothing. The settings start out complete and safe.</summary>
    private static async Task<string> StartAsync(string environment, string provider, string changes)
    {
        var settings = new Dictionary<string, string>
        {
            ["Host"] = "mail.example.test", ["Tls"] = "StartTls", ["UserName"] = "user", ["Password"] = Password,
            ["SenderAddress"] = "no-reply@origin.test", ["SendingHost"] = "origin.test"
        };
        foreach (var change in changes.Split(';', StringSplitOptions.RemoveEmptyEntries))
            settings[change[..change.IndexOf('=', StringComparison.Ordinal)]] = change[(change.IndexOf('=', StringComparison.Ordinal) + 1)..];

        // On hold, so that no accepted worker does anything. There is no database behind this address.
        var arguments = new WorkerSettings { Hold = "on" }.Arguments("Host=127.0.0.1;Port=1;Username=x;Password=x;Database=x")
            .Select(argument => argument.StartsWith("--environment=", StringComparison.Ordinal) ? $"--environment={environment}" : argument)
            .Append($"--Email:Provider={provider}")
            .Concat(settings.Select(setting => $"--Email:Smtp:{setting.Key}={setting.Value}"));
        var builder = WorkerHost.CreateBuilder([.. arguments], [new NotificationModule()]);
        // The modules that this one needs would bring settings of their own.
        builder.Host.UseServiceProviderFactory(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = false }));
        await using var worker = builder.BuildWorker();
        try
        {
            await worker.StartAsync(TestContext.Current.CancellationToken);
            await worker.StopAsync(TestContext.Current.CancellationToken);
            return "";
        }
        catch (Exception exception) when (exception is OptionsValidationException
            || (exception is AggregateException { InnerExceptions: var all } && all.All(item => item is OptionsValidationException)))
        {
            return exception.ToString();
        }
    }
}
