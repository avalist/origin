using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Http;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Files;

/// <summary>
/// TF-08-TC03 and TC07, through a small API on the real web server and the real local storage. The test server of
/// ASP.NET Core has no size limits of its own, so it could not show how the two limits work together.
/// </summary>
public sealed class PrivateFileTests(DatabaseFixture server)
{
    private const string Pdf = "application/pdf";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FileIsStoredDownloadedAndDeleted()
    {
        await using var host = await FileHost.StartAsync(server.FileSettings);
        var id = NewId();
        var spans = new ConcurrentBag<string>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity => spans.Add(string.Join(' ', activity.TagObjects.Select(tag => tag.Value)))
        };
        ActivitySource.AddActivityListener(listener);

        using var stored = await host.UploadAsync(id, PdfOf(2000));
        using var download = await host.Client.GetAsync(FileHost.File(id), CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, stored.StatusCode);
        Assert.Equal(PdfOf(2000), await download.Content.ReadAsByteArrayAsync(CancellationToken));
        Assert.Equal(Pdf, download.Content.Headers.ContentType?.ToString());
        Assert.Equal("attachment; filename=document.pdf; filename*=UTF-8''document.pdf", download.Content.Headers.ContentDisposition?.ToString());
        Assert.Equal("no-store", download.Headers.CacheControl?.ToString());
        Assert.Equal("nosniff", Assert.Single(download.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("sandbox", Assert.Single(download.Headers.GetValues("Content-Security-Policy")));

        // The second deletion finds nothing, and still counts as done.
        for (var i = 0; i < 2; i++)
        {
            using var deleted = await host.Client.DeleteAsync(FileHost.File(id), CancellationToken);
            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        }

        await ExpectUnavailableAsync(await host.Client.GetAsync(FileHost.File(id), CancellationToken));
        Assert.DoesNotContain(spans, tags => tags.Contains(FileHost.KeyOf(id), StringComparison.Ordinal));
        Assert.Contains(host.Logs, line => line.Contains("File storage failed to open", StringComparison.Ordinal));
        Assert.DoesNotContain(host.Logs, line => line.Contains(FileHost.KeyOf(id), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FileOfExactlyTheLimitIsTakenAndOneByteMoreIsNot(bool withLength)
    {
        await using var host = await FileHost.StartAsync(server.FileSettings);
        var id = NewId();

        using var largest = await host.UploadAsync(id, PdfOf(PrivateFile.MaxSize), withLength);
        using var tooLarge = await host.UploadAsync(NewId(), PdfOf(PrivateFile.MaxSize + 1), withLength);

        Assert.Equal(HttpStatusCode.NoContent, largest.StatusCode);
        await ExpectProblemAsync(tooLarge, HttpStatusCode.RequestEntityTooLarge, "payload_too_large");
        using var deleted = await host.Client.DeleteAsync(FileHost.File(id), CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OnlyFilesFailWithoutStorage(bool configured)
    {
        // Nothing listens on port 1.
        var settings = configured
            ? new Dictionary<string, string?>(server.FileSettings) { ["Files:Endpoint"] = "http://127.0.0.1:1" }
            : [];
        await using var host = await FileHost.StartAsync(settings);

        await ExpectUnavailableAsync(await host.UploadAsync(NewId(), PdfOf(200)));
        await ExpectUnavailableAsync(await host.Client.GetAsync(FileHost.File(NewId()), CancellationToken));
        using var other = await host.Client.GetAsync(new Uri("/api/v1/other", UriKind.Relative), CancellationToken);
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);
    }

    [Theory]
    [InlineData("Files:Endpoint", "http://files.example.test", "must use HTTPS")]
    [InlineData("Files:SecretKey", "", "belong together")]
    public async Task UnsafeOrIncompleteSettingsStopTheHostOutsideDevelopment(string setting, string value, string problem)
    {
        var settings = new Dictionary<string, string?>(server.FileSettings) { ["Files:Endpoint"] = "https://files.example.test", [setting] = value };

        var failure = await Assert.ThrowsAsync<OptionsValidationException>(() => FileHost.StartAsync(settings, "Production"));

        Assert.Contains(problem, failure.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(server.FileSettings["Files:SecretKey"]!, failure.Message, StringComparison.Ordinal);
    }

    private static string NewId() => Guid.NewGuid().ToString("N");

    /// <summary>A complete PDF of exactly this many bytes.</summary>
    private static byte[] PdfOf(int size)
    {
        const string start = "%PDF-1.4\nxref\n";
        const string end = "\nstartxref\n9\n%%EOF\n";
        return Encoding.ASCII.GetBytes(start + new string('x', size - start.Length - end.Length) + end);
    }

    private static Task ExpectUnavailableAsync(HttpResponseMessage response) =>
        ExpectProblemAsync(response, HttpStatusCode.ServiceUnavailable, "files_unavailable");

    private static async Task ExpectProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        using (response)
        {
            Assert.Equal(status, response.StatusCode);
            var problem = JsonElement.Parse(await response.Content.ReadAsStringAsync(CancellationToken));
            Assert.Equal(code, problem.GetProperty("code").GetString());
        }
    }

    /// <summary>Uses the file contract the way a module does.</summary>
    private sealed class FileHost : IAsyncDisposable
    {
        private readonly WebApplication _app;

        private FileHost(WebApplication app, LogLines logs)
        {
            _app = app;
            Logs = logs.Lines;
            Client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        }

        public HttpClient Client { get; }

        public IReadOnlyCollection<string> Logs { get; }

        public static async Task<FileHost> StartAsync(IEnumerable<KeyValuePair<string, string?>> settings, string environment = "Development")
        {
            var logs = new LogLines();
            var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { EnvironmentName = environment });
            builder.WebHost.UseKestrel(options => options.Listen(IPAddress.Loopback, 0));
            builder.Logging.AddProvider(logs);
            builder.Configuration.AddInMemoryCollection(settings);
            builder.Services.AddRouting();
            builder.Services.AddApiConventions();
            builder.Services.AddPrivateFiles(builder.Configuration);

            var app = builder.Build();
            app.UseApiProblems();
            var api = app.MapApi();
            api.MapGet("/other", () => TypedResults.Ok());
            api.MapPost("/files/{id}", async (string id, HttpRequest request, IPrivateFileStore files, CancellationToken cancellationToken) =>
            {
                var read = await request.ReadPrivateFileAsync(cancellationToken);
                return read.TryGetValue(out var file)
                    ? (await files.PutAsync(KeyOf(id), file, cancellationToken)).ToHttpResult(() => TypedResults.NoContent())
                    : read.ToHttpResult(_ => TypedResults.NoContent());
            }).AcceptsPrivateFile();
            api.MapGet("/files/{id}", async (string id, IPrivateFileStore files, CancellationToken cancellationToken) =>
                (await files.OpenAsync(KeyOf(id), cancellationToken)).ToHttpResult(content => PrivateFileHttp.Download(content, Pdf, "document")));
            api.MapDelete("/files/{id}", async (string id, IPrivateFileStore files, CancellationToken cancellationToken) =>
                (await files.DeleteAsync(KeyOf(id), cancellationToken)).ToHttpResult(() => TypedResults.NoContent()));

            try
            {
                await app.StartAsync(CancellationToken);
                return new FileHost(app, logs);
            }
            catch
            {
                await app.DisposeAsync();
                throw;
            }
        }

        /// <summary>Differs from the ID in the address, so that finding it in a log or trace means that storage leaked it.</summary>
        public static string KeyOf(string id) => $"key-{id}";

        public static Uri File(string id) => new($"/api/v1/files/{id}", UriKind.Relative);

        public async Task<HttpResponseMessage> UploadAsync(string id, byte[] file, bool withLength = true)
        {
            using var content = new ByteArrayContent(file);
            content.Headers.ContentType = new MediaTypeHeaderValue(Pdf);
            using var request = new HttpRequestMessage(HttpMethod.Post, File(id)) { Content = content };
            if (!withLength)
            {
                content.Headers.ContentLength = null;
                request.Headers.TransferEncodingChunked = true;
            }

            return await Client.SendAsync(request, CancellationToken);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await _app.DisposeAsync();
        }
    }

    private sealed class LogLines : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Lines { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
                Lines.Enqueue($"{formatter(state, exception)} {exception}");
        }

        public void Dispose()
        {
        }
    }
}
