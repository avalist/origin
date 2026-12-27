using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Http;

/// <summary>Every request here is raw HTTP, so no client validation can hide a gap in the server.</summary>
public sealed class ErrorContractTests(DatabaseFixture database) : DatabaseTest(database)
{
    private const string Marker = "marker-7f3a";
    private const string Items = "/api/v1/reference/items";

    /// <summary>Method, path, body, content type, then the expected status and code.</summary>
    public static TheoryData<string, string, string?, string, int, string> Failures { get; } = new()
    {
        { "POST", Items, $$"""{"name":"","quantity":-1,"extra":"{{Marker}}"}""", "application/json", 400, "validation_failed" },
        { "POST", Items, $$"""{"name":"{{Marker}}","quantity":""", "application/json", 400, "bad_request" },
        { "POST", Items, $$"""{"name":"ok","quantity":"{{Marker}}"}""", "application/json", 400, "bad_request" },
        { "POST", Items, """{"name":"ok","quantity":"1"}""", "application/json", 400, "bad_request" },
        { "POST", Items, "", "application/json", 400, "bad_request" },
        { "POST", Items, Marker, "text/plain", 415, "unsupported_media_type" },
        { "PUT", Items, "{}", "application/json", 405, "method_not_allowed" },
        { "GET", $"{Items}/00000000-0000-0000-0000-000000000000?q={Marker}", null, "", 404, "item_not_found" },
        { "GET", $"/api/v1/{Marker}?q={Marker}", null, "", 404, "not_found" },
        { "GET", $"/api/v1/reference/exception?marker={Marker}", null, "", 500, "server_error" },
        { "GET", "/api/v1/reference/exception", null, "", 400, "bad_request" },
        { "POST", "/api/v1/reference/too-large", null, "", 413, "payload_too_large" },
        { "GET", "/api/v1/reference/status/401", null, "", 401, "unauthorized" },
        { "GET", "/api/v1/reference/status/403", null, "", 403, "forbidden" },
        { "GET", "/api/v1/reference/status/429", null, "", 429, "rate_limited" }
    };

    [Fact]
    public async Task EveryFailureUsesTheProblemShapeWithoutSubmittedValues()
    {
        foreach (var environment in (string[])["Production", "Development"])
        {
            await using var host = await ApiTestHost.StartAsync(Database.App, environment, CancellationToken);
            foreach (var row in Failures)
            {
                var (method, path, body, contentType, status, code) = row.Data;
                var (problem, raw) = await SendAsync(host, method, path, body, contentType, status);

                Assert.Equal(code, problem.GetProperty("code").GetString());
                Assert.DoesNotContain(Marker, raw, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("secret", raw, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("Exception", raw, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public async Task ValidationListsEachFieldAndLogsOnlyNamesAndCodes()
    {
        await using var host = await StartAsync();

        var (problem, _) = await SendAsync(host, "POST", Items, $$"""{"name":" ","quantity":-4711,"x":"{{Marker}}"}""", "application/json", 400);

        Assert.Equal("urn:origin:error:validation_failed", problem.GetProperty("type").GetString());
        Assert.Equal("""{"name":[{"code":"name_required","message":"Enter a name"}],"quantity":[{"code":"quantity_negative","message":"Enter zero or more"}]}""",
            problem.GetProperty("errors").GetRawText());
        var log = Assert.Single(host.Logs, entry => entry.Message.StartsWith("Validation failed", StringComparison.Ordinal));
        Assert.Contains("name:name_required, quantity:quantity_negative", log.Message, StringComparison.Ordinal);
        Assert.Contains(problem.GetProperty("traceId").GetString()!, log.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(host.Logs, entry => entry.Message.Contains("4711", StringComparison.Ordinal)
            || entry.Message.Contains(Marker, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ConflictIsReportedWithoutTheSubmittedName()
    {
        await using var host = await StartAsync();
        var body = $$"""{"name":"{{Marker}}","quantity":1}""";
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var created = await host.Client.PostAsync(new Uri(Items, UriKind.Relative), content, CancellationToken);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var found = await host.Client.GetAsync(created.Headers.Location, CancellationToken);
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);

        var (problem, raw) = await SendAsync(host, "POST", Items, body, "application/json", 409);

        Assert.Equal("name_taken", problem.GetProperty("code").GetString());
        Assert.False(problem.TryGetProperty("errors", out _));
        Assert.DoesNotContain(Marker, raw, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DatabaseFailureIsLoggedWithoutItsMessageAndHidesSqlFromTheClient()
    {
        await using var host = await StartAsync();
        await Database.DropSchemasAsync();

        var (problem, raw) = await SendAsync(host, "POST", Items, $$"""{"name":"{{Marker}}","quantity":1}""", "application/json", 500);

        Assert.Equal("server_error", problem.GetProperty("code").GetString());
        foreach (var hidden in (string[])["relation", "INSERT", "reference", "42P01", Marker])
            Assert.DoesNotContain(hidden, raw, StringComparison.OrdinalIgnoreCase);

        var log = Assert.Single(host.Logs, entry => entry.Message.StartsWith("Unhandled exception", StringComparison.Ordinal));
        Assert.Equal(LogLevel.Error, log.Level);
        Assert.Null(log.Exception);
        Assert.Contains("Npgsql.PostgresException, SQLSTATE 42P01", log.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("relation", log.Message, StringComparison.Ordinal);
        Assert.Contains(problem.GetProperty("traceId").GetString()!, log.Message, StringComparison.Ordinal);
    }

    private Task<ApiTestHost> StartAsync() => ApiTestHost.StartAsync(Database.App, "Production", CancellationToken);

    /// <summary>Sends the request and checks everything that is the same for every failure.</summary>
    private static async Task<(JsonElement Problem, string Raw)> SendAsync(
        ApiTestHost host, string method, string path, string? body, string contentType, int status)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(path, UriKind.Relative));
        if (body is not null)
            request.Content = new StringContent(body, Encoding.UTF8, contentType);

        using var response = await host.Client.SendAsync(request, CancellationToken);
        var raw = await response.Content.ReadAsStringAsync(CancellationToken);

        Assert.True(status == (int)response.StatusCode, $"{method} {path} returned {(int)response.StatusCode}, not {status}: {raw}");
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = JsonElement.Parse(raw);
        Assert.Equal(status, problem.GetProperty("status").GetInt32());
        Assert.Equal($"urn:origin:error:{problem.GetProperty("code").GetString()}", problem.GetProperty("type").GetString());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        Assert.StartsWith("00-", problem.GetProperty("traceId").GetString(), StringComparison.Ordinal);
        Assert.False(problem.TryGetProperty("instance", out _));
        return (problem, raw);
    }
}
