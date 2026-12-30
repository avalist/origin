using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Npgsql;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Content;

/// <summary>Calls the routes of the CMS directly. Each test uses a brand of its own.</summary>
public sealed class CmsRouteTests(DatabaseFixture server)
{
    private const string Contents = "/api/storefront-contents";

    /// <summary>What Payload and Next.js answer by themselves, with an ID that does not exist.</summary>
    private static readonly string[] Paths =
    [
        "/", "/admin", "/admin/login", "/api", "/api/", "/api/access", "/api/og", "/api/graphql", "/api/graphql-playground",
        "/api/payload-jobs/run", "/api/payload-kv", "/api/payload-migrations", "/api/payload-preferences", "/api/payload-preferences/x",
        "/api/payload-locked-documents", "/api/globals/x", "/api/users", "/api/users/first-register", "/api/services", "/api/services/login",
        "/api/services/me", "/api/services/init", "/api/services/first-register", "/api/services/forgot-password", "/api/services/refresh-token",
        Contents, $"{Contents}/", $"{Contents}/count", $"{Contents}/access", $"{Contents}/access/{Guid.Empty}", $"{Contents}/versions",
        $"{Contents}/versions/{Guid.Empty}", $"{Contents}/{Guid.Empty}", $"{Contents}/{Guid.Empty}/duplicate", $"{Contents}/%2e%2e/services",
        "/_next/image?url=%2Fx&w=64&q=75", "/_next/data/x.json", "/health/x"
    ];

    private static readonly HttpMethod[] Methods =
        [HttpMethod.Get, HttpMethod.Head, HttpMethod.Options, HttpMethod.Post, HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete];

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(null)]
    [InlineData("wrong")]
    public async Task NothingAnswersWithoutTheRightKey(string? key)
    {
        var cms = await server.GetCmsAsync();

        var answered = await SweepAsync(cms, key, status => status is not (HttpStatusCode.Unauthorized or HttpStatusCode.NotFound));

        Assert.Empty(answered);
    }

    /// <summary>The operations themselves are covered below, so here they get an ID that does not exist, or no content.</summary>
    [Fact]
    public async Task TheKeyOpensOnlyTheOperationsThatTheApiNeeds()
    {
        var cms = await server.GetCmsAsync();

        var answered = await SweepAsync(cms, CmsProcess.Key, status => status != HttpStatusCode.NotFound);

        Assert.Equal(
            new[]
            {
                $"GET {Contents} OK",
                $"POST {Contents} UnsupportedMediaType",
                $"PATCH {Contents}/{Guid.Empty} UnsupportedMediaType",
                $"GET {Contents}/versions BadRequest",
                $"GET {Contents}/versions/{Guid.Empty} Forbidden"
            }.Order(), answered.Order());
    }

    /// <summary>TF-11-TC10. The CMS runs with a current and a next key.</summary>
    [Fact]
    public async Task BothTheCurrentAndTheNextKeyWork()
    {
        var cms = await server.GetCmsAsync();

        foreach (var key in (string[])[CmsProcess.Key, CmsProcess.NextKey])
        {
            using var response = await SendAsync(cms, HttpMethod.Get, Contents, Guid.CreateVersion7(), key: key);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task EachSaveKeepsAnExactVersion()
    {
        var cms = await server.GetCmsAsync();
        var brand = Guid.CreateVersion7();
        var first = FullContent(brand);

        var document = await CreateAsync(cms, brand, first);
        var firstVersion = await FindVersionAsync(cms, brand, document, first);

        // Everything optional is taken away, which must not bring back the earlier values.
        var second = FullContent(brand);
        second["theme"] = new JsonObject { ["palette"] = "forest" };
        var hero = second["blocks"]![0]!.DeepClone().AsObject();
        hero.Remove("text");
        second["blocks"] = new JsonArray(hero);
        // Keeps the ID of the first save's block, as an editor does.
        hero["id"] = first["blocks"]![0]!["id"]!.DeepClone();
        using (var updated = await SendAsync(cms, HttpMethod.Patch, $"{Contents}/{document}", brand, second))
            Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var secondVersion = await FindVersionAsync(cms, brand, document, second);

        AssertSame(first, await ReadVersionAsync(cms, brand, firstVersion));
        AssertSame(second, await ReadVersionAsync(cms, brand, secondVersion));

        // The document of a brand can be found again after a lost answer.
        using var found = await SendAsync(cms, HttpMethod.Get, Contents, brand);
        Assert.Equal(document, (await ReadAsync(found))["docs"]!.AsArray().Single()!["id"]!.GetValue<string>());
    }

    /// <summary>TF-11-TC02.</summary>
    [Fact]
    public async Task ABrandReachesOnlyItsOwnContent()
    {
        var cms = await server.GetCmsAsync();
        var (owner, other) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        var content = FullContent(owner);
        var document = await CreateAsync(cms, owner, content);
        var version = await FindVersionAsync(cms, owner, document, content);

        using var withoutBrand = await SendAsync(cms, HttpMethod.Get, $"{Contents}/versions/{version}", brand: null);
        using var read = await SendAsync(cms, HttpMethod.Get, $"{Contents}/versions/{version}", other);
        using var found = await SendAsync(cms, HttpMethod.Get, VersionsOf(document, content), other);
        using var changed = await SendAsync(cms, HttpMethod.Patch, $"{Contents}/{document}", other, FullContent(other));
        using var taken = await SendAsync(cms, HttpMethod.Patch, $"{Contents}/{document}", owner, FullContent(other));
        using var created = await SendAsync(cms, HttpMethod.Post, Contents, other, FullContent(Guid.CreateVersion7()));

        Assert.Equal(HttpStatusCode.BadRequest, withoutBrand.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Empty((await ReadAsync(found))["docs"]!.AsArray());
        Assert.Equal(HttpStatusCode.Forbidden, changed.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, taken.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, created.StatusCode);
        AssertSame(content, await ReadVersionAsync(cms, owner, version));
    }

    [Theory]
    [InlineData("blocks[0].heading", """{"heading":"<b>x</b>"}""")]
    [InlineData("blocks[0].heading", """{"heading":"a\nb"}""")]
    [InlineData("blocks[0].text", """{"text":"a\u0000b"}""")]
    [InlineData("blocks[0]", """{"onclick":"x"}""")]
    [InlineData("blocks[0]", """{"blockType":"html"}""")]
    [InlineData("blocks[0].schemaVersion", """{"schemaVersion":2}""")]
    public async Task ContentThatBreaksTheBlockRulesIsRefused(string path, string change)
    {
        var cms = await server.GetCmsAsync();
        var brand = Guid.CreateVersion7();
        var content = FullContent(brand);
        foreach (var (name, value) in JsonNode.Parse(change)!.AsObject())
            content["blocks"]![0]![name] = value?.DeepClone();

        using var response = await SendAsync(cms, HttpMethod.Post, Contents, brand, content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(path, (await ReadAsync(response))["errors"]![0]!["data"]!["path"]!.GetValue<string>());
        using var found = await SendAsync(cms, HttpMethod.Get, Contents, brand);
        Assert.Empty((await ReadAsync(found))["docs"]!.AsArray());
    }

    /// <summary>TF-11-TC09, for the CMS.</summary>
    [Fact]
    public async Task OneLineIsLoggedPerRequestWithoutContentKeysOrDatabaseMessages()
    {
        // The wrong password makes the database refuse, which Payload would log with the message.
        await using var broken = await server.StartCmsAsync(("PGPASSWORD", "marker-password"));
        var cms = await server.GetCmsAsync();
        var (brand, trace) = (Guid.CreateVersion7(), Guid.NewGuid().ToString("N"));
        var content = FullContent(brand);
        content["blocks"]![0]!["heading"] = "marker-heading";
        var invalid = FullContent(brand);
        invalid["blocks"]![0]!["marker-field"] = "marker-value";

        using var saved = await SendAsync(cms, HttpMethod.Post, Contents, brand, content, trace: trace);
        using var refused = await SendAsync(cms, HttpMethod.Post, Contents, brand, invalid, trace: trace);
        // A second document for the same brand breaks a unique index.
        using var repeated = await SendAsync(cms, HttpMethod.Post, Contents, brand, content, trace: trace);
        using var wrongKey = await SendAsync(cms, HttpMethod.Get, "/marker-path?q=marker-query", brand, key: "marker-key", trace: trace);
        using var unavailable = await SendAsync(broken, HttpMethod.Get, Contents, brand, trace: trace);
        using var health = await broken.Client.GetAsync(new Uri("/health", UriKind.Relative), CancellationToken);

        Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, repeated.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, unavailable.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, health.StatusCode);
        Assert.Equal(
            ["content.create 201", "content.create 400", "content.create 400", "refused 401"], await ReadLogAsync(cms, trace, 4));
        Assert.Equal(["content.find 503"], await ReadLogAsync(broken, trace, 1));
        foreach (var secret in (string[])["marker", CmsProcess.Key, CmsProcess.NextKey, "password", "insert into", "duplicate key", "    at "])
        {
            Assert.DoesNotContain(secret, cms.Output, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(secret, broken.Output, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("CMS_KEY")]
    [InlineData("CMS_KEY_NEXT")]
    [InlineData("PAYLOAD_SECRET")]
    public async Task TheCmsDoesNotStartWithAShortSecret(string name)
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => server.StartCmsAsync((name, "too-short")));

        Assert.Contains($"Set at least 32 characters for: {name}.", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("too-short", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>TF-11-TC03, for the tables that the CMS uses.</summary>
    [Theory]
    [InlineData("ALTER TABLE storefront_contents ADD COLUMN extra int")]
    [InlineData("DROP TABLE _storefront_contents_v")]
    [InlineData("TRUNCATE _storefront_contents_v")]
    public async Task TheRunningCmsCannotChangeItsTables(string sql)
    {
        await server.GetCmsAsync();

        var exception = await Assert.ThrowsAsync<PostgresException>(() => DatabaseFixture.ExecuteAsync(server.Cms, sql));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }

    /// <summary>Calls every path with every method and returns those with an unexpected answer.</summary>
    private static async Task<IReadOnlyList<string>> SweepAsync(CmsProcess cms, string? key, Func<HttpStatusCode, bool> isUnexpected)
    {
        var answered = new List<string>();
        foreach (var path in Paths)
        {
            foreach (var method in Methods)
            {
                using var response = await SendAsync(cms, method, path, Guid.CreateVersion7(), key: key);
                if (isUnexpected(response.StatusCode))
                    answered.Add($"{method} {path} {response.StatusCode}");
            }
        }

        return answered;
    }

    private static async Task<HttpResponseMessage> SendAsync(
        CmsProcess cms, HttpMethod method, string path, Guid? brand, JsonObject? content = null, string? key = "", string? trace = null)
    {
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        if (key is not null)
            request.Headers.Add("X-Cms-Key", key.Length == 0 ? CmsProcess.Key : key);
        if (brand is not null)
            request.Headers.Add("X-Cms-Brand", brand.ToString());
        if (trace is not null)
            request.Headers.Add("traceparent", $"00-{trace}-00f067aa0ba902b7-01");
        if (content is not null)
            request.Content = JsonContent.Create(content);
        return await cms.Client.SendAsync(request, CancellationToken);
    }

    private static async Task<string> CreateAsync(CmsProcess cms, Guid brand, JsonObject content)
    {
        using var response = await SendAsync(cms, HttpMethod.Post, Contents, brand, content);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await ReadAsync(response))["doc"]!["id"]!.GetValue<string>();
    }

    private static async Task<string> FindVersionAsync(CmsProcess cms, Guid brand, string document, JsonObject content)
    {
        using var response = await SendAsync(cms, HttpMethod.Get, VersionsOf(document, content), brand);
        return (await ReadAsync(response))["docs"]!.AsArray().Single()!["id"]!.GetValue<string>();
    }

    private static string VersionsOf(string document, JsonObject content) =>
        $"{Contents}/versions?documentId={document}&saveId={content["saveId"]}";

    private static async Task<JsonNode> ReadVersionAsync(CmsProcess cms, Guid brand, string version)
    {
        using var response = await SendAsync(cms, HttpMethod.Get, $"{Contents}/versions/{version}", brand);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ReadAsync(response))["version"]!;
    }

    private static async Task<JsonNode> ReadAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonNode>(CancellationToken))!;

    /// <summary>The lines can arrive just after the answers.</summary>
    private static async Task<IReadOnlyList<string>> ReadLogAsync(CmsProcess cms, string trace, int count)
    {
        IReadOnlyList<string> lines = [];
        for (var attempt = 0; attempt < 50 && lines.Count < count; attempt++)
        {
            if (attempt > 0)
                await Task.Delay(100, CancellationToken);
            lines = [.. cms.Output.Split('\n').Where(line => line.Contains(trace, StringComparison.Ordinal))
                .Select(line => JsonNode.Parse(line)!).Select(line => $"{line["operation"]} {line["status"]}")];
        }

        return lines;
    }

    /// <summary>Compares the content, without null values and the fields that Payload adds.</summary>
    private static void AssertSame(JsonNode expected, JsonNode actual)
    {
        string[] fields = ["brandId", "saveId", "schemaVersion", "theme", "blocks"];
        var content = new JsonObject(fields.Select(name => KeyValuePair.Create(name, actual[name]?.DeepClone())));
        foreach (var image in content["blocks"]!.AsArray().SelectMany(block => block!["images"]?.AsArray() ?? []))
            image!.AsObject().Remove("id");
        RemoveNulls(content);

        Assert.True(JsonNode.DeepEquals(expected, content), content.ToJsonString());
    }

    private static void RemoveNulls(JsonNode? node)
    {
        if (node is JsonObject item)
        {
            foreach (var name in item.Where(pair => pair.Value is null).Select(pair => pair.Key).ToList())
                item.Remove(name);
            foreach (var (_, value) in item)
                RemoveNulls(value);
        }
        else if (node is JsonArray list)
        {
            foreach (var value in list)
                RemoveNulls(value);
        }
    }

    /// <summary>Every block type, with every field.</summary>
    private static JsonObject FullContent(Guid brand)
    {
        static Guid Id() => Guid.CreateVersion7();
        return JsonSerializer.SerializeToNode(new
        {
            brandId = brand,
            saveId = Id(),
            schemaVersion = 1,
            theme = new { palette = "cream", logoImageId = Id(), bannerImageId = Id() },
            blocks = new object[]
            {
                new { id = Id(), blockType = "hero", schemaVersion = 1, heading = "กาแฟจากดอย", text = "บรรทัดแรก\nบรรทัดที่สอง <3" },
                new { id = Id(), blockType = "story", schemaVersion = 1, heading = "เรื่องของเรา", text = "a < b", imageId = Id(), imageAlt = "สวน" },
                new
                {
                    id = Id(), blockType = "gallery", schemaVersion = 1, heading = "ภาพ",
                    images = new[] { new { imageId = Id(), alt = "หนึ่ง" }, new { imageId = Id(), alt = "สอง" } }
                },
                new { id = Id(), blockType = "products", schemaVersion = 1, heading = "สินค้า", productIds = new[] { Id(), Id() } },
                new { id = Id(), blockType = "announcement", schemaVersion = 1, text = "เปิดวันจันทร์" },
                new { id = Id(), blockType = "contact", schemaVersion = 1, heading = "ติดต่อ", channelIds = new[] { Id() } }
            }
        })!.AsObject();
    }
}
