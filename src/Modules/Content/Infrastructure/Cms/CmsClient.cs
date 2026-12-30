using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Content.Domain;

namespace Origin.Modules.Content.Infrastructure.Cms;

/// <summary>Where the CMS keeps one exact version of the content.</summary>
internal sealed record StoredVersion(Guid DocumentId, Guid VersionId);

/// <summary>
/// Stores and reads exact versions in the CMS. It has its own <see cref="HttpClient"/> instead of one from the
/// factory, whose defaults repeat a failed read for longer than a save may hold its lock.
/// </summary>
internal sealed partial class CmsClient(IOptions<CmsOptions> options, ILogger<CmsClient> logger) : IDisposable
{
    private const string Contents = "/api/storefront-contents";

    /// <summary>For all calls of one save or one read together.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    private readonly HttpClient? _client = CreateClient(options.Value);

    /// <summary>
    /// Stores the content as a new version, or finds the one that an earlier attempt with the same save ID left
    /// behind. It is read back before it counts as stored.
    /// </summary>
    /// <param name="brandId">The brand that owns the content.</param>
    /// <param name="documentId">Null if no save of this brand has been recorded.</param>
    /// <param name="saveId">Identifies this save.</param>
    /// <param name="content">Content that has been checked.</param>
    /// <param name="hash">The fingerprint of the content.</param>
    /// <param name="cancellationToken">Stops the calls.</param>
    public Task<Result<StoredVersion>> StoreAsync(Guid brandId, Guid? documentId, Guid saveId, StorefrontContent content,
        string hash, CancellationToken cancellationToken) =>
        WithinLimitAsync(async token =>
        {
            if (documentId is null)
            {
                var documents = await SendAsync<Page<Document>>(HttpMethod.Get, Contents, brandId, null, token);
                if (!documents.TryGetValue(out var page))
                    return documents.Errors[0];
                documentId = page.Docs.FirstOrDefault()?.Id;
            }

            if (documentId is { } known)
            {
                var earlier = await FindAsync(brandId, known, saveId, token);
                if (!earlier.TryGetValue(out var versions))
                    return earlier.Errors[0];
                if (versions.Length > 0)
                    return await ConfirmAsync(brandId, known, versions, hash, ContentError.SaveIdReused(), token);
            }

            var body = ToCms(brandId, saveId, content);
            var written = documentId is { } existing
                ? await SendAsync<Written>(HttpMethod.Patch, $"{Contents}/{existing}", brandId, body, token)
                : await SendAsync<Written>(HttpMethod.Post, Contents, brandId, body, token);
            if (!written.TryGetValue(out var answer))
                return written.Errors[0];

            var stored = await FindAsync(brandId, answer.Doc.Id, saveId, token);
            return stored.TryGetValue(out var found)
                ? await ConfirmAsync(brandId, answer.Doc.Id, found, hash, ContentError.CmsContentInvalid(), token)
                : stored.Errors[0];
        }, cancellationToken);

    /// <summary>Returns the content only if it is the brand's own and has this fingerprint.</summary>
    public Task<Result<StorefrontContent>> ReadAsync(
        Guid brandId, Guid versionId, string hash, CancellationToken cancellationToken) =>
        WithinLimitAsync(token => ReadExactAsync(brandId, versionId, hash, token), cancellationToken);

    /// <summary>
    /// Says what the CMS holds under this version ID, without judging it. It fails with <c>cms_content_invalid</c> if
    /// the version is gone or belongs to another brand.
    /// </summary>
    public Task<Result<StoredContent>> InspectAsync(Guid brandId, Guid versionId, CancellationToken cancellationToken) =>
        WithinLimitAsync(async token =>
            (await SendAsync<VersionItem>(HttpMethod.Get, $"{Contents}/versions/{versionId}", brandId, null, token))
                .Map(item => new StoredContent(
                    Guid.TryParse(item.Version["brandId"]?.ToString(), out var owner) ? owner : null,
                    FromCms(item.Version, owner)?.Fingerprint())), cancellationToken);

    /// <summary>Runs several calls that share one limit. A store or read inside it cannot take longer.</summary>
    public async Task<Result<T>> WithinLimitAsync<T>(
        Func<CancellationToken, Task<Result<T>>> call, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(Limit);
        try
        {
            return await call(limit.Token);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException
                                          || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            // A message can hold an address or part of an answer.
            LogFailure(logger, exception.GetType().Name);
            return ContentError.CmsUnavailable();
        }
    }

    public void Dispose() => _client?.Dispose();

    private static HttpClient? CreateClient(CmsOptions options) => string.IsNullOrWhiteSpace(options.Endpoint)
        ? null
        : new HttpClient(new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            // Notices a new address of the CMS.
            PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        })
        {
            BaseAddress = new Uri(options.Endpoint),
            DefaultRequestHeaders = { { "X-Cms-Key", options.Key } }
        };

    /// <summary>Takes the oldest version with the right content. A slow attempt can have left more than one.</summary>
    private async Task<Result<StoredVersion>> ConfirmAsync(Guid brandId, Guid documentId, VersionItem[] versions,
        string hash, Error noMatch, CancellationToken cancellationToken)
    {
        if (versions.FirstOrDefault(item => FromCms(item.Version, brandId)?.Fingerprint() == hash) is not { } match)
            return noMatch;
        var read = await ReadExactAsync(brandId, match.Id, hash, cancellationToken);
        return read.Map(_ => new StoredVersion(documentId, match.Id));
    }

    private async Task<Result<VersionItem[]>> FindAsync(
        Guid brandId, Guid documentId, Guid saveId, CancellationToken cancellationToken) =>
        (await SendAsync<Page<VersionItem>>(HttpMethod.Get,
            $"{Contents}/versions?documentId={documentId}&saveId={saveId}", brandId, null, cancellationToken)).Map(page => page.Docs);

    private async Task<Result<StorefrontContent>> ReadExactAsync(
        Guid brandId, Guid versionId, string hash, CancellationToken cancellationToken)
    {
        var read = await SendAsync<VersionItem>(HttpMethod.Get, $"{Contents}/versions/{versionId}", brandId, null, cancellationToken);
        if (!read.TryGetValue(out var item))
            return read.Errors[0];
        if (FromCms(item.Version, brandId) is { } content && content.Fingerprint() == hash)
            return content;
        LogMismatch(logger, brandId);
        return ContentError.CmsContentInvalid();
    }

    private async Task<Result<T>> SendAsync<T>(
        HttpMethod method, string path, Guid brandId, JsonObject? body, CancellationToken cancellationToken)
    {
        if (_client is null)
            return ContentError.CmsUnavailable();

        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        request.Headers.Add("X-Cms-Brand", brandId.ToString());
        if (body is not null)
            request.Content = JsonContent.Create(body);
        using var response = await _client.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
            return (await response.Content.ReadFromJsonAsync<T>(cancellationToken))!;

        LogRefusal(logger, method.Method, (int)response.StatusCode);
        if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
        {
            // The recorded document or version is gone, or belongs to another brand.
            LogMismatch(logger, brandId);
            return ContentError.CmsContentInvalid();
        }

        // Only a broken content rule names a field.
        return response.StatusCode == HttpStatusCode.BadRequest && await ReadFieldAsync(response, cancellationToken) is { } field
            ? ContentError.BlockInvalid(field)
            : ContentError.CmsUnavailable();
    }

    private static async Task<string?> ReadFieldAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var refusal = await response.Content.ReadFromJsonAsync<Refusal>(cancellationToken);
        return refusal?.Errors?.FirstOrDefault()?.Data?.Path?.Replace("blockType", "type", StringComparison.Ordinal);
    }

    private static JsonObject ToCms(Guid brandId, Guid saveId, StorefrontContent content)
    {
        var body = JsonSerializer.SerializeToNode(content, StorefrontContent.Json)!.AsObject();
        foreach (var block in Objects(body["blocks"]))
            Rename(block, "type", "blockType");
        body["brandId"] = brandId;
        body["saveId"] = saveId;
        return body;
    }

    /// <summary>Null if it belongs to another brand, or has a field or type that this version does not know.</summary>
    private static StorefrontContent? FromCms(JsonObject version, Guid brandId)
    {
        if (version["brandId"]?.ToString() != brandId.ToString())
            return null;

        // Leaves out what Payload adds: other fields, null for a field without a value, and IDs of gallery images.
        string[] fields = ["schemaVersion", "theme", "blocks"];
        var content = new JsonObject(fields.Select(name => KeyValuePair.Create(name, version[name]?.DeepClone())));
        RemoveNulls(content);
        foreach (var block in Objects(content["blocks"]))
        {
            Rename(block, "blockType", "type");
            foreach (var image in Objects(block["images"]))
                image.Remove("id");
        }

        try
        {
            return content.Deserialize<StorefrontContent>(StorefrontContent.Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IEnumerable<JsonObject> Objects(JsonNode? list) => (list as JsonArray ?? []).OfType<JsonObject>();

    private static void Rename(JsonObject item, string from, string to)
    {
        var value = item[from];
        item.Remove(from);
        item[to] = value;
    }

    private static void RemoveNulls(JsonNode? node)
    {
        if (node is JsonObject item)
        {
            foreach (var name in item.Where(field => field.Value is null).Select(field => field.Key).ToList())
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "The CMS could not be used: {Failure}")]
    private static partial void LogFailure(ILogger logger, string failure);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The CMS answered a {Method} request with status {StatusCode}")]
    private static partial void LogRefusal(ILogger logger, string method, int statusCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "The CMS does not hold the recorded content of storefront {BrandId}")]
    private static partial void LogMismatch(ILogger logger, Guid brandId);

    private sealed record Page<T>([property: JsonRequired] T[] Docs);

    private sealed record Document([property: JsonRequired] Guid Id);

    private sealed record Written([property: JsonRequired] Document Doc);

    private sealed record VersionItem([property: JsonRequired] Guid Id, [property: JsonRequired] JsonObject Version);

    private sealed record Refusal(RefusedField[]? Errors);

    private sealed record RefusedField(RefusedPath? Data);

    private sealed record RefusedPath(string? Path);
}
