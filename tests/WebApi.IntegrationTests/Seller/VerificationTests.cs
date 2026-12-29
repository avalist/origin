using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using static Origin.WebApi.IntegrationTests.Seller.Verifications;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>US-009: the owner describes the business, adds evidence and submits it, through the API and real storage.</summary>
public sealed class VerificationTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private readonly DatabaseFixture _server = server;
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private AdminBrowser _owner = null!;
    private Operator _account = null!;
    private Guid _brand;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        (_brand, _account, _owner) = await _api.BrandWithOwnerAsync(Database, _operator, "owner@example.test");
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-009-AC01.</summary>
    [Fact]
    public async Task ACompleteDraftIsSubmittedAndThenFixed()
    {
        var (identity, _) = await _owner.CompleteDraftAsync();
        // A second click on "start" keeps the draft.
        await _owner.ExpectAsync(HttpStatusCode.NoContent, Draft);

        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);

        var submission = await _owner.InProgressAsync();
        Assert.Equal((1, "submitted"), (submission.GetProperty("number").GetInt32(), submission.Text("status")));
        Assert.Equal("Synthetic Coffee Co., Ltd.", submission.GetProperty("details").Text("legalName"));
        Assert.Equal([$"submitted coffee,tea maker 1 1 {_account.Email}"], await QueryAsync("""
            SELECT concat_ws(' ', status, array_to_string(categories, ','), array_to_string(roles, ','), checklist_version,
                agreement_version, email)
            FROM seller.submissions JOIN seller.agreement_acceptances ON agreement_acceptances.id = acceptance_id
                JOIN identity.users ON users.id = submitted_by
            """));
        Assert.Equal([$"brand_user submission {_brand}"], await QueryAsync("""
            SELECT concat_ws(' ', actor_type, target_type, scope_id) FROM audit.records WHERE action = 'verification.submitted'
            """));

        await _owner.ExpectAsync(HttpStatusCode.Conflict, Draft);
        await _owner.SaveDetailsAsync(Details()).ExpectAsync(HttpStatusCode.Conflict, "submission_waiting");
        await _owner.SaveDocumentsAsync().ExpectAsync(HttpStatusCode.Conflict, "submission_waiting");
        await _owner.UploadAsync("identity", PdfWith("late")).ExpectAsync(HttpStatusCode.Conflict, "submission_waiting");
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.Conflict, "submission_waiting");
        await _owner.DeleteAsync($"{Draft}/files/{identity}").ExpectAsync(HttpStatusCode.Conflict, "file_in_use");
    }

    /// <summary>US-009-AC02.</summary>
    [Fact]
    public async Task AnIncompleteDraftIsRefusedAndEachDocumentToFixIsNamed()
    {
        await _owner.ExpectAsync(HttpStatusCode.NoContent, Draft);
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.Conflict, "agreement_required");
        await _owner.AcceptAgreementAsync();
        await _owner.SaveDetailsAsync(Details()).ExpectAsync(HttpStatusCode.NoContent);
        await _owner.UploadedAsync("premises");
        var yesterday = DateOnly.FromDateTime(_api.Clock.GetUtcNow().UtcDateTime).AddDays(-1);
        await _owner.SaveDocumentsAsync(yesterday, noFoodPermitReason: null).ExpectAsync(HttpStatusCode.NoContent);

        using var response = await _owner.SubmitAsync();

        var problem = await response.ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal("submission_incomplete", problem.Text("code"));
        Assert.Equal(
            ["documents.food_permit document_missing", "documents.identity document_missing", "documents.premises document_expired"],
            problem.GetProperty("errors").EnumerateObject()
                .Select(field => $"{field.Name} {Assert.Single(field.Value.EnumerateArray()).Text("code")}")
                .Order(StringComparer.Ordinal));
        Assert.Equal("draft", (await _owner.InProgressAsync()).Text("status"));
    }

    [Fact]
    public async Task AnOlderPageCannotOverwriteOrSubmitTheDraft()
    {
        await _owner.CompleteDraftAsync();
        var seen = await _owner.DraftVersionAsync();
        await _owner.SaveDetailsAsync(Details(), seen).ExpectAsync(HttpStatusCode.NoContent);

        await _owner.SaveDetailsAsync(Details(), seen).ExpectAsync(HttpStatusCode.Conflict, "submission_changed");
        await _owner.PostAsync($"{Draft}/submit", new { version = seen }).ExpectAsync(HttpStatusCode.Conflict, "submission_changed");
    }

    /// <summary>US-009-AC03 and TF-08-TC02.</summary>
    [Fact]
    public async Task OnlyTheOwnerOfTheBrandReceivesADocumentAndEachOpeningIsAudited()
    {
        var (file, _) = await _owner.CompleteDraftAsync();
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        var path = $"verification/files/{file}";
        var (_, _, other) = await _api.BrandWithOwnerAsync(Database, _operator, "other@example.test");
        var staffAccount = await _api.EnrolledAsync("staff@example.test", Area.Brand);
        await Database.JoinBrandAsync(_brand, staffAccount.Email, "staff", [.. BrandRights.All]);
        var staff = await _api.SignedInAsync(staffAccount);

        Assert.Equal(HttpStatusCode.Forbidden, await staff.StatusAsync(path));
        Assert.Equal(HttpStatusCode.Forbidden, await staff.StatusAsync("verification"));
        Assert.Equal(HttpStatusCode.Unauthorized, await _api.Browser(Area.Brand).StatusAsync(path));
        await other.RawGetAsync(path).ExpectAsync(HttpStatusCode.NotFound, "file_unknown");
        await other.RawGetAsync($"verification/files/{Guid.CreateVersion7()}").ExpectAsync(HttpStatusCode.NotFound, "file_unknown");
        await other.ExpectAsync(HttpStatusCode.NoContent, Draft);
        await other.DeleteAsync($"{Draft}/files/{file}").ExpectAsync(HttpStatusCode.NotFound, "file_unknown");
        await other.PutAsync($"{Draft}/documents", new
        {
            version = 1, documents = (object[])[new { fileId = file, expiresOn = (string?)null, neverExpires = true }],
            noFoodPermitReason = (string?)null, contentRightsConfirmed = false
        }).ExpectAsync(HttpStatusCode.Conflict, "submission_changed");
        Assert.Empty(await OpeningsAsync());

        using var download = await _owner.RawGetAsync(path);

        Assert.Equal(PdfWith("Synthetic"), await download.Content.ReadAsByteArrayAsync(CancellationToken));
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal([$"brand_user {file} {_brand}"], await OpeningsAsync());

        Task<IReadOnlyList<string>> OpeningsAsync() => QueryAsync(
            "SELECT concat_ws(' ', actor_type, target_id, scope_id) FROM audit.records WHERE action = 'evidence.opened'");
    }

    /// <summary>US-009-AC04.</summary>
    [Fact]
    public async Task AnUnsafeFileIsRefusedAndNotKept()
    {
        await _owner.ExpectAsync(HttpStatusCode.NoContent, Draft);

        await _owner.UploadAsync("identity", []).ExpectAsync(HttpStatusCode.BadRequest, "file_empty");
        await _owner.UploadAsync("identity", "<script>"u8.ToArray()).ExpectAsync(HttpStatusCode.BadRequest, "file_type_invalid");
        await _owner.UploadAsync("identity", PdfWith("text"), "text/html").ExpectAsync(HttpStatusCode.BadRequest, "file_type_invalid");
        await _owner.UploadAsync("identity", new byte[PrivateFile.MaxSize + 1])
            .ExpectAsync(HttpStatusCode.RequestEntityTooLarge, "payload_too_large");
        await _owner.UploadAsync("selfie", PdfWith("text")).ExpectAsync(HttpStatusCode.BadRequest, "validation_failed");

        Assert.Empty(await QueryAsync("SELECT id::text FROM seller.evidence_files"));
    }

    [Fact]
    public async Task AVersionTakesAtMostTwentyFiles()
    {
        await _owner.ExpectAsync(HttpStatusCode.NoContent, Draft);
        for (var i = 0; i < 20; i++)
            await _owner.UploadedAsync("premises");

        await _owner.UploadAsync("premises", PdfWith("one more")).ExpectAsync(HttpStatusCode.Conflict, "file_limit");
    }

    /// <summary>US-009-AC05.</summary>
    [Fact]
    public async Task APauseStopsEveryChangeButNotReadingOrRemovingFiles()
    {
        var (file, _) = await _owner.CompleteDraftAsync();
        await _operator.PauseAsync("brand_onboarding", _brand);

        await _owner.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", Draft);
        await _owner.SaveDetailsAsync(Details()).ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");
        await _owner.SaveDocumentsAsync().ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");
        await _owner.UploadAsync("identity", PdfWith("text")).ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");

        Assert.Equal("Synthetic Coffee", (await _owner.InProgressAsync()).GetProperty("details").Text("publicName"));
        Assert.Equal(HttpStatusCode.OK, await _owner.StatusAsync($"verification/files/{file}"));
        await _owner.DeleteAsync($"{Draft}/files/{file}").ExpectAsync(HttpStatusCode.NoContent);
        Assert.Single((await _owner.InProgressAsync()).GetProperty("documents").EnumerateArray());
    }

    /// <summary>US-009-AC06, and what an owner must not decide themselves.</summary>
    [Fact]
    public async Task BankDetailsAndAStatusInARequestAreNotStoredOrShown()
    {
        await _owner.ExpectAsync(HttpStatusCode.NoContent, Draft);
        var details = Details();
        details["bankAccount"] = "marker-bank-1";
        await _owner.PutAsync(Draft, new
        {
            version = 1, details, payee = "marker-bank-2", status = "approved", validUntil = "2030-01-01"
        }).ExpectAsync(HttpStatusCode.NoContent);

        var shown = await _owner.GetAsync("verification");

        Assert.Equal("draft", shown.GetProperty("inProgress").Text("status"));
        Assert.DoesNotContain("marker-bank", shown.GetRawText(), StringComparison.Ordinal);
        Assert.Empty(await QueryAsync("SELECT 'found' FROM seller.submissions s WHERE s::text LIKE '%marker-bank%'"));
    }

    /// <summary>US-012 needs this: a new version starts as a copy, and shared files outlive the draft.</summary>
    [Fact]
    public async Task ANewVersionCopiesTheLastOneAndKeepsItsFiles()
    {
        var (file, _) = await _owner.CompleteDraftAsync();
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        // Operators decide through the API from the next chunk on.
        await DatabaseFixture.ExecuteAsync(Database.App, """
            UPDATE seller.submissions SET status = 'correction_required', decided_at = now(), decided_by = gen_random_uuid(),
                decision_reason = 'Synthetic reason'
            """);

        await _owner.ExpectAsync(HttpStatusCode.NoContent, Draft);

        var draft = await _owner.InProgressAsync();
        Assert.Equal((2, "draft"), (draft.GetProperty("number").GetInt32(), draft.Text("status")));
        Assert.Equal("Synthetic Coffee", draft.GetProperty("details").Text("publicName"));
        Assert.All(draft.GetProperty("documents").EnumerateArray(), item => Assert.True(item.GetProperty("neverExpires").GetBoolean()));

        await _owner.DeleteAsync($"{Draft}/files/{file}").ExpectAsync(HttpStatusCode.NoContent);

        Assert.Single((await _owner.InProgressAsync()).GetProperty("documents").EnumerateArray());
        Assert.Equal(HttpStatusCode.OK, await _owner.StatusAsync($"verification/files/{file}"));
        Assert.Empty(await QueryAsync("SELECT id::text FROM seller.outbox_messages"));
        await _owner.DeleteAsync($"{Draft}/files/{file}").ExpectAsync(HttpStatusCode.Conflict, "file_in_use");
    }

    /// <summary>TF-08-TC06.</summary>
    [Fact]
    public async Task UploadsAreOffOutsideDevelopment()
    {
        await _owner.ExpectAsync(HttpStatusCode.NoContent, Draft);
        // Only what the handlers see is changed. A real Production host also needs HTTPS origins and a certificate.
        await using var production = new AdminApi(Database.App, _api.Clock, builder => builder.ConfigureTestServices(
            services => services.AddSingleton<IHostEnvironment>(
                new HostingEnvironment { EnvironmentName = Environments.Production })));
        var owner = await production.SignedInAsync(_account);

        await owner.UploadAsync("identity", PdfWith("text")).ExpectAsync(HttpStatusCode.Forbidden, "uploads_disabled");

        Assert.Empty(await QueryAsync("SELECT id::text FROM seller.evidence_files"));
    }

    /// <summary>TF-08-TC02 and TC04: nothing that leaves the database rows names the content, the key or the details.</summary>
    [Fact]
    public async Task LogsTracesMetricsEventsAuditsAndResponsesHoldNoSubmittedDataOrKeys()
    {
        var signals = new ConcurrentQueue<string>();
        using var spans = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity => signals.Enqueue(
                $"span {activity.DisplayName} {string.Join(' ', activity.TagObjects.Select(tag => tag.Value))} "
                + string.Join(' ', activity.Events.SelectMany(item => item.Tags).Select(tag => tag.Value)))
        };
        ActivitySource.AddActivityListener(spans);
        using var metrics = new MeterListener { InstrumentPublished = (instrument, listener) => listener.EnableMeasurementEvents(instrument) };
        metrics.SetMeasurementEventCallback<double>((instrument, _, tags, _) => signals.Enqueue(Describe(instrument, tags)));
        metrics.SetMeasurementEventCallback<long>((instrument, _, tags, _) => signals.Enqueue(Describe(instrument, tags)));
        metrics.SetMeasurementEventCallback<int>((instrument, _, tags, _) => signals.Enqueue(Describe(instrument, tags)));
        metrics.Start();
        await using var api = Database.ApiWithFiles(_server, _api.Clock, builder => builder.ConfigureTestServices(
            services => services.AddSingleton<ILoggerProvider>(new LogLines(signals))));
        var owner = await api.SignedInAsync(_account);
        var details = Details();
        foreach (var field in (string[])["legalName", "addressLine", "contactName", "publicName"])
            details[field] = $"marker-secret-{field}";
        details["contactEmail"] = "marker-secret-email@example.test";

        await owner.AcceptAgreementAsync();
        await owner.ExpectAsync(HttpStatusCode.NoContent, Draft);
        await owner.SaveDetailsAsync(details).ExpectAsync(HttpStatusCode.NoContent);
        details["contactEmail"] = "marker-secret-invalid";
        await owner.SaveDetailsAsync(details).ExpectAsync(HttpStatusCode.BadRequest, "validation_failed");
        var file = await owner.UploadedAsync("identity", "marker-secret-content");
        var removed = await owner.UploadedAsync("premises", "marker-secret-content");
        await owner.DeleteAsync($"{Draft}/files/{removed}").ExpectAsync(HttpStatusCode.NoContent);
        await owner.UploadedAsync("premises");
        await owner.SaveDocumentsAsync(noFoodPermitReason: "marker-secret-reason").ExpectAsync(HttpStatusCode.NoContent);
        var shown = await owner.GetAsync("verification");
        Assert.Equal(HttpStatusCode.OK, await owner.StatusAsync($"verification/files/{file}"));
        await owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);

        // Missing objects make storage itself fail, with an error that would name the key.
        var keys = await QueryAsync("SELECT object_key FROM seller.evidence_files");
        Assert.Equal(3, keys.Count);
        foreach (var key in keys)
            Assert.True((await api.Services.GetRequiredService<IPrivateFileStore>().DeleteAsync(key, CancellationToken)).IsSuccess);
        await owner.RawGetAsync($"verification/files/{file}").ExpectAsync(HttpStatusCode.ServiceUnavailable, "files_unavailable");

        foreach (var row in await QueryAsync("SELECT r::text FROM audit.records r UNION ALL SELECT m::text FROM seller.outbox_messages m"))
            signals.Enqueue($"row {row}");
        foreach (var kind in (string[])["span ", "metric ", "log ", "row "])
            Assert.Contains(signals, line => line.StartsWith(kind, StringComparison.Ordinal));
        Assert.DoesNotContain(signals, line => keys.Append("marker-secret").Any(secret => line.Contains(secret, StringComparison.Ordinal)));
        Assert.Contains(signals, line => line.Contains("File storage failed to open", StringComparison.Ordinal));
        var response = shown.GetRawText();
        Assert.All(keys.Append(new Uri(_server.FileSettings["Files:Endpoint"]!).Authority).Append(_server.FileSettings["Files:AccessKey"]!),
            secret => Assert.DoesNotContain(secret, response, StringComparison.Ordinal));

        static string Describe(Instrument instrument, ReadOnlySpan<KeyValuePair<string, object?>> tags) =>
            $"metric {instrument.Name} {string.Join(' ', tags.ToArray().Select(tag => tag.Value))}";
    }

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);

    private sealed class LogLines(ConcurrentQueue<string> lines) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            lines.Enqueue($"log {formatter(state, exception)} {exception}");

        public void Dispose()
        {
        }
    }
}
