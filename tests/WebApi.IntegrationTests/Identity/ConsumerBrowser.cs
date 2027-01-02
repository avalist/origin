using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Reporting;

namespace Origin.WebApi.IntegrationTests.Identity;

/// <summary>Calls the consumer area as the storefront does: with its origin and without a CSRF token.</summary>
internal sealed class ConsumerBrowser(HttpClient client, CookieContainer cookies)
{
    public const string Origin = "http://localhost:3000";
    public const string Base = "/api/v1/consumer/";
    public const string SessionCookie = "__Host-origin-consumer";
    public const string CodeCookie = "__Host-origin-code";
    public const string ProviderCookie = "__Host-origin-provider";

    private static readonly Uri Host = new("https://localhost/");

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    /// <summary>The value of a cookie that this browser holds.</summary>
    public string? Cookie(string name) => cookies.GetCookies(Host)[name]?.Value;

    /// <summary>Puts a copied cookie into this browser.</summary>
    public void Receive(string name, string value) =>
        cookies.SetCookies(Host, $"{name}={value}; path=/; secure; httponly");

    public Task<HttpResponseMessage> RawGetAsync(string path) =>
        client.GetAsync(new Uri(Base + path, UriKind.Relative), CancellationToken);

    public async Task<JsonElement> GetAsync(string path)
    {
        using var response = await RawGetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
    }

    /// <summary>Opens a public page or link as the storefront passes it on, and gives its status.</summary>
    public async Task<HttpStatusCode> VisitAsync(string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/public/" + path);
        Assert.True(request.Headers.TryAddWithoutValidation("User-Agent", CountingApi.Browser));
        using var response = await client.SendAsync(request, CancellationToken);
        return response.StatusCode;
    }

    /// <summary>Opens an address that leads elsewhere, and gives the address of the next page.</summary>
    public async Task<string> FollowAsync(string path)
    {
        using var response = await RawGetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response.Headers.Location!.OriginalString;
    }

    public Task<HttpResponseMessage> PostAsync(string path, object? body = null, string? origin = Origin) =>
        SendAsync(HttpMethod.Post, path, body, origin);

    public Task<HttpResponseMessage> PutAsync(string path) => SendAsync(HttpMethod.Put, path, null, Origin);

    public Task<HttpResponseMessage> DeleteAsync(string path) => SendAsync(HttpMethod.Delete, path, null, Origin);

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body, string? origin)
    {
        using var request = new HttpRequestMessage(method, Base + path);
        // Without it, what the consumer does is not counted.
        Assert.True(request.Headers.TryAddWithoutValidation("User-Agent", CountingApi.Browser));
        if (body is not null)
            request.Content = JsonContent.Create(body);
        if (origin is not null)
            request.Headers.Add("Origin", origin);
        return await client.SendAsync(request, CancellationToken);
    }

    public async Task<JsonElement> ExpectAsync(HttpStatusCode expected, string path, object? body = null)
    {
        using var response = await PostAsync(path, body);
        var text = await response.Content.ReadAsStringAsync(CancellationToken);
        Assert.True(response.StatusCode == expected, $"{path}: {(int)response.StatusCode} {text}");
        return text.Length == 0 ? default : JsonElement.Parse(text);
    }

    /// <summary>Disconnects a provider. Gives the error code, or null if it worked.</summary>
    public Task<string?> DisconnectAsync(string provider) => RemoveAsync("providers/" + provider);

    /// <summary>Deletes the account. Gives the error code, or null if it worked.</summary>
    public Task<string?> DeleteAccountAsync() => RemoveAsync("account");

    private async Task<string?> RemoveAsync(string path)
    {
        using var response = await DeleteAsync(path);
        return response.StatusCode == HttpStatusCode.NoContent
            ? null
            : (await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken)).GetProperty("code").GetString();
    }

    public async Task RefusedAsync(HttpStatusCode expected, string code, string path, object? body = null) =>
        Assert.Equal(code, (await ExpectAsync(expected, path, body)).GetProperty("code").GetString());

    public Task RequestCodeAsync(string email) => ExpectAsync(HttpStatusCode.Accepted, "sign-in/code", new { email });

    /// <summary>Whether this browser is signed in.</summary>
    public async Task<bool> IsSignedInAsync()
    {
        using var response = await RawGetAsync("session");
        Assert.Contains(response.StatusCode, (HttpStatusCode[])[HttpStatusCode.OK, HttpStatusCode.Unauthorized]);
        return response.StatusCode == HttpStatusCode.OK;
    }
}
