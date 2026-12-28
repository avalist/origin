using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Origin.Modules.Notification.Domain;
using Origin.Modules.Notification.Infrastructure.Email;
using Origin.Modules.Notification.Infrastructure.Email.Smtp;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Notification;

/// <summary>TF-13-TC05: every way in which one attempt can end. The SMTP provider needs no database.</summary>
public sealed class SmtpEmailSenderTests(DatabaseFixture servers)
{
    private const string Address = "marker-address@example.test";

    [Theory]
    [InlineData(SmtpFault.None, "accepted", "smtp_250")]
    [InlineData(SmtpFault.DroppedAfterAnswer, "accepted", "smtp_250")]
    [InlineData(SmtpFault.UnknownUser, "rejected", "smtp_550")]
    [InlineData(SmtpFault.MessageRefused, "rejected", "smtp_554")]
    [InlineData(SmtpFault.Busy, "temporary_failure", "smtp_421")]
    [InlineData(SmtpFault.SenderRefused, "temporary_failure", "smtp_550")]
    [InlineData(SmtpFault.MessageDeferred, "temporary_failure", "smtp_452")]
    [InlineData(SmtpFault.WrongPassword, "temporary_failure", "authentication")]
    [InlineData(SmtpFault.SilentGreeting, "temporary_failure", "timeout")]
    [InlineData(SmtpFault.SilentRecipient, "temporary_failure", "timeout")]
    [InlineData(SmtpFault.SilentAfterMessage, "unknown", "timeout")]
    [InlineData(SmtpFault.DroppedAfterMessage, "unknown", "connection")]
    public async Task EachEndingHasAResultAndAFixedCode(SmtpFault fault, string result, string code)
    {
        using var server = new FakeSmtpServer(fault);
        var isSilent = fault is SmtpFault.SilentGreeting or SmtpFault.SilentRecipient or SmtpFault.SilentAfterMessage;

        var outcome = await SendAsync(server.Port, options =>
        {
            options.SendTimeout = isSilent ? TimeSpan.FromSeconds(2) : SmtpOptions.LongestSend;
            if (fault == SmtpFault.WrongPassword)
                (options.UserName, options.Password) = ("user", "marker-password");
        });

        Assert.Equal(new EmailOutcome(result, code), outcome);
    }

    [Fact]
    public async Task NoServerIsATemporaryFailure()
    {
        using var free = new TcpListener(System.Net.IPAddress.Loopback, 0);
        free.Start();
        var port = ((System.Net.IPEndPoint)free.LocalEndpoint).Port;
        free.Stop();

        Assert.Equal(new EmailOutcome("temporary_failure", "connection"), await SendAsync(port));
    }

    [Fact]
    public async Task NothingIsSentToAServerThatDoesNotOfferTls()
    {
        using var server = new FakeSmtpServer();

        var outcome = await SendAsync(server.Port, options =>
            (options.Tls, options.UserName, options.Password) = (SmtpTls.StartTls, "user", "marker-password"));

        Assert.Equal(new EmailOutcome("temporary_failure", "tls"), outcome);
        Assert.DoesNotContain(server.Received, line =>
            line.StartsWith("AUTH", StringComparison.Ordinal) || line.StartsWith("MAIL", StringComparison.Ordinal)
            || line.Contains("marker", StringComparison.Ordinal));
    }

    [Fact]
    public async Task NothingIsSentToAServerWithAnUntrustedCertificate()
    {
        using var file = new TestCertificate();
        using var certificate = X509CertificateLoader.LoadPkcs12FromFile(file.Path, file.Password);
        using var server = new FakeSmtpServer(certificate: certificate);

        Assert.Equal(new EmailOutcome("temporary_failure", "tls"), await SendAsync(server.Port, options => options.Tls = SmtpTls.Implicit));
        Assert.DoesNotContain(server.Received, line => line.Length > 0);
    }

    [Fact]
    public async Task ThaiArrivesUnchangedAndTheMessageDoesNotNameThisMachine()
    {
        var notice = new NoticeText("หยุดกิจกรรมชั่วคราว: ญี่ปุ่น & <ผู้>", ["น้ำ ที่ ผู้ ญี่ปุ่น <b>", "ย่อหน้าที่สอง"]);
        var address = $"{Guid.NewGuid():N}@example.test";
        var message = EmailMessage.For(Guid.CreateVersion7(), address, notice);

        var outcome = await SendAsync(servers.Smtp.Port, message: message);

        Assert.Equal("accepted", outcome.Result);
        var found = Assert.Single(await Mailbox.ReadAsync(servers.Mailpit, address));
        Assert.Equal(notice.Title, found.GetProperty("Subject").GetString());
        Assert.Equal($"{message.Id:N}@origin.test", found.GetProperty("MessageID").GetString());
        Assert.Equal(message.Text.TrimEnd(), Lines(found.GetProperty("Text").GetString()!));
        Assert.Equal(Lines(message.Html), Lines(found.GetProperty("HTML").GetString()!));
        Assert.Contains("<p>น้ำ ที่ ผู้ ญี่ปุ่น &lt;b&gt;</p>", WebUtilityFree(message.Html), StringComparison.Ordinal);
        var raw = await Mailbox.RawAsync(servers.Mailpit, found);
        Assert.Contains("Auto-Submitted: auto-generated", raw, StringComparison.Ordinal);
        Assert.Contains("+0000", raw.Split('\n').First(line => line.StartsWith("Date:", StringComparison.Ordinal)), StringComparison.Ordinal);
        Assert.Contains("from origin.test", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Environment.MachineName, raw, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The encoder writes some characters as numbers, which mean the same.</summary>
    private static string WebUtilityFree(string html) =>
        System.Text.RegularExpressions.Regex.Replace(html, "&#([0-9]+);", match =>
            char.ConvertFromUtf32(int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)));

    private static string Lines(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd();

    private static Task<EmailOutcome> SendAsync(int port, Action<SmtpOptions>? configure = null, EmailMessage? message = null)
    {
        var options = new SmtpOptions
        {
            Host = "127.0.0.1", Port = port, Tls = SmtpTls.None, SenderAddress = "no-reply@origin.test", SendingHost = "origin.test"
        };
        configure?.Invoke(options);
        return new SmtpEmailSender(Options.Create(options)).SendAsync(
            message ?? EmailMessage.For(Guid.CreateVersion7(), Address, new NoticeText("title", ["body"])),
            TestContext.Current.CancellationToken);
    }
}

/// <summary>Reads what arrived in Mailpit.</summary>
internal static class Mailbox
{
    private static readonly HttpClient Client = new();

    /// <summary>Every message for one address, with its text and HTML.</summary>
    public static async Task<IReadOnlyList<JsonElement>> ReadAsync(Uri mailpit, string address)
    {
        var found = await GetAsync(mailpit, $"api/v1/search?query={Uri.EscapeDataString($"to:\"{address}\"")}");
        List<JsonElement> messages = [];
        foreach (var item in found.GetProperty("messages").EnumerateArray())
            messages.Add(await GetAsync(mailpit, $"api/v1/message/{item.GetProperty("ID").GetString()}"));
        return messages;
    }

    public static Task<string> RawAsync(Uri mailpit, JsonElement message) => Client.GetStringAsync(
        new Uri(mailpit, $"api/v1/message/{message.GetProperty("ID").GetString()}/raw"), TestContext.Current.CancellationToken);

    private static Task<JsonElement> GetAsync(Uri mailpit, string path) =>
        Client.GetFromJsonAsync<JsonElement>(new Uri(mailpit, path), TestContext.Current.CancellationToken);
}
