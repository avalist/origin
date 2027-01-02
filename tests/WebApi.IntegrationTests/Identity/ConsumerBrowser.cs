using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Origin.WebApi.IntegrationTests.Identity;

/// <summary>Calls the consumer area as the storefront does: with its origin and without a CSRF token.</summary>
internal sealed class ConsumerBrowser(HttpClient client, CookieContainer cookies)
{
    public const string Origin = "http://localhost:3000";
    public const string Base = "/api/v1/consumer/";
    public const string SessionCookie = "__Host-origin-consumer";
    public const string CodeCookie = "__Host-origin-code";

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

    public async Task<HttpResponseMessage> PostAsync(string path, object? body = null, string? origin = Origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Base + path);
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
