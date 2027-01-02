using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Origin.BackgroundJobs;
using Origin.Modules.Audit;
using Origin.Modules.Campaigns;
using Origin.Modules.Catalogue;
using Origin.Modules.Content;
using Origin.Modules.Engagement;
using Origin.Modules.Identity;
using Origin.Modules.Notification;
using Origin.Modules.Operations;
using Origin.Modules.Reporting;
using Origin.Modules.Seller;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Notification;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Outbox;

namespace Origin.WebApi.IntegrationTests.Identity;

/// <summary>Tests of consumers, with an operator, the real worker and the mail server.</summary>
public abstract partial class ConsumerTest(DatabaseFixture database) : OutboxTest(database), IAsyncLifetime
{
    /// <summary>Nothing is left to do now. The deletion of codes waits for a day.</summary>
    private const string Sent = """
        SELECT 'done' WHERE NOT EXISTS (
            SELECT 1 FROM identity.outbox_messages
                WHERE processed_at IS NULL AND failed_at IS NULL AND next_attempt_at <= clock_timestamp()
            UNION ALL SELECT 1 FROM notification.outbox_messages WHERE processed_at IS NULL AND failed_at IS NULL)
        """;

    private protected const string CodesKey = "ConsumerEmailCodes:Enabled";

    // Mailpit is shared, so each test has its own addresses.
    protected string Run { get; } = Guid.NewGuid().ToString("N");
    private protected ConcurrentQueue<string> ApiLogs { get; } = new();
    private protected AdminApi Api { get; private set; } = null!;
    private protected AdminBrowser Operator { get; private set; } = null!;

    protected string Email => $"consumer-{Run}@example.test";

    /// <summary>Whether codes by email are on. They are off unless a setting says otherwise.</summary>
    private protected virtual bool EmailCodes => true;

    /// <summary>Settings of the API that only these tests need.</summary>
    private protected virtual void Configure(IWebHostBuilder builder)
    {
    }

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        Api = new AdminApi(Database.App, configure: builder =>
        {
            builder.UseSetting("Logging:LogLevel:Default", "Trace")
                .ConfigureTestServices(services => services.AddSingleton<ILoggerProvider>(new LogCollector(ApiLogs)));
            if (EmailCodes)
                builder.UseSetting(CodesKey, "true");
            Configure(builder);
        });
        Operator = await Api.SignedInAsync(await Api.EnrolledAsync($"operator-{Run}@example.test"));
        await Operator.ApproveAsync("consumer_accounts");
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await Api.DisposeAsync();
        await DisposeAsync();
    }

    private protected async Task<ConsumerBrowser> SignedInAsync(string email)
    {
        var used = await CodesAsync(email);
        var browser = Api.Visitor();
        await browser.RequestCodeAsync(email);
        await VerifyAsync(browser, await ReadCodeAsync(email, [.. used]));
        return browser;
    }

    private protected static Task<JsonElement> VerifyAsync(ConsumerBrowser browser, string code) =>
        browser.ExpectAsync(HttpStatusCode.OK, "sign-in/verify", new { code });

    /// <summary>Lets the worker send what is waiting, and reads the one code that is not among the others.</summary>
    private protected async Task<string> ReadCodeAsync(string email, params string[] others)
    {
        await RunWorkerAsync();
        return Assert.Single((await CodesAsync(email)).Except(others));
    }

    /// <summary>The codes in the mailbox of this address, the newest first.</summary>
    private protected async Task<IReadOnlyList<string>> CodesAsync(string email) =>
        [.. (await Mailbox.ReadAsync(Database.Mailpit, email)).Select(message => Code().Match(message.Text("Text")!))
            .Where(match => match.Success).Select(match => match.Value)];

    /// <summary>Runs a worker until nothing is left to do now.</summary>
    private protected async Task RunWorkerAsync(params string[] arguments)
    {
        var builder = WorkerHost.CreateBuilder(
            [.. new WorkerSettings().Arguments(Database.Worker), "--Email:Provider=smtp", "--Email:Smtp:Host=127.0.0.1",
                $"--Email:Smtp:Port={Database.Smtp.Port}", "--Email:Smtp:Tls=None",
                "--Email:Smtp:SenderAddress=no-reply@origin.test", "--Email:Smtp:SendingHost=origin.test", .. arguments],
            [new IdentityModule(), new AuditModule(), new OperationsModule(), new NotificationModule(), new SellerModule(),
                new CatalogueModule(), new ContentModule(), new ReportingModule(), new CampaignsModule(), new EngagementModule()]);
        await using var worker = builder.BuildWorker();
        await worker.StartAsync(CancellationToken);
        await UntilAsync(Sent);
        await worker.StopAsync(CancellationToken);
        if (arguments.Length > 0)
        {
            Assert.True(worker.Services.GetRequiredService<TracerProvider>().ForceFlush());
            Assert.True(worker.Services.GetRequiredService<MeterProvider>().ForceFlush());
            Assert.True(worker.Services.GetRequiredService<LoggerProvider>().ForceFlush());
        }
    }

    [GeneratedRegex(@"^\d{6}(?=\r?$)", RegexOptions.Multiline)]
    private static partial Regex Code();

    private sealed class LogCollector(ConcurrentQueue<string> entries) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            entries.Enqueue($"{formatter(state, exception)} {exception}");

        public void Dispose()
        {
        }
    }
}
