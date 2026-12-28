extern alias WebApi;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Identity.Domain;

namespace Origin.WebApi.IntegrationTests.Identity;

/// <summary>A clock that moves only when a test says so.</summary>
internal sealed class TestClock : TimeProvider
{
    private DateTimeOffset _now = DateTimeOffset.UtcNow;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan time) => _now += time;

    /// <summary>The code an authenticator app would show, some time steps away from now.</summary>
    public string Code(string secret, int steps = 0) =>
        Totp.Code(Totp.DecodeBase32(secret), (_now.ToUnixTimeSeconds() / 30) + steps);
}

internal sealed record Operator(string Email, string Password, string Secret, IReadOnlyList<string> RecoveryCodes);

/// <summary>One API instance on the test database.</summary>
internal sealed class AdminApi : IAsyncDisposable
{
    public const string Origin = "http://localhost:3002";
    public const string Password = "Correct-horse-battery-1";
    public const string Base = "/api/v1/admin/";

    private readonly WebApplicationFactory<WebApi::Program> _factory;

    public AdminApi(string connectionString, TestClock? clock = null, Action<IWebHostBuilder>? configure = null)
    {
        Clock = clock ?? new TestClock();
        _factory = new WebApplicationFactory<WebApi::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Development)
                .UseSetting("ConnectionStrings:businessdb", connectionString)
                .UseSetting(ApiSecurityExtensions.AdminOriginKey, Origin)
                .UseSetting(RecoverySettings.EnvironmentKey, "test")
                .UseSetting(RecoverySettings.HoldKey, "off")
                .UseSetting(RecoverySettings.PeriodKey, "period-1")
                .ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock));
            configure?.Invoke(builder);
        });
    }

    public TestClock Clock { get; }

    public IServiceProvider Services => _factory.Services;

    /// <summary>A browser: it keeps its own cookies.</summary>
    public AdminBrowser Browser(string scheme = "https") => new(_factory.CreateClient(
        new WebApplicationFactoryClientOptions { BaseAddress = new Uri($"{scheme}://localhost") }));

    /// <summary>A request that carries exactly this session token, such as an old one.</summary>
    public async Task<HttpStatusCode> StatusWithTokenAsync(string token, string path = "auth/session")
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false
        });
        using var request = new HttpRequestMessage(HttpMethod.Get, Base + path);
        request.Headers.Add("Cookie", $"__Host-origin-admin={token}");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    public async Task<T> ManageAsync<T>(Func<IOperatorAdministration, Task<T>> command)
    {
        using var scope = _factory.Services.CreateScope();
        return await command(scope.ServiceProvider.GetRequiredService<IOperatorAdministration>());
    }

    public static OperatorCommand Command(string email) => new(email, "Test Admin", "Ticket 42: synthetic operator");

    public async Task<string> AddAsync(string email = "operator@example.test")
    {
        var result = await ManageAsync(operators => operators.AddAsync(Command(email), TestContext.Current.CancellationToken));
        Assert.True(result.TryGetValue(out var issued));
        return issued.Code;
    }

    /// <summary>An operator who has finished setup. The clock then moves on, so that a new code can be used.</summary>
    public async Task<Operator> EnrolledAsync(string email = "operator@example.test")
    {
        var code = await AddAsync(email);
        var browser = Browser();
        await browser.ExpectAsync(HttpStatusCode.OK, "auth/setup", new { email, setupCode = code });
        var secret = (await browser.GetAsync("auth/enrollment")).GetProperty("secret").GetString()!;
        var completed = await browser.ExpectAsync(
            HttpStatusCode.OK, "auth/enrollment", new { code = Clock.Code(secret), password = Password });
        Clock.Advance(TimeSpan.FromMinutes(1));
        return new Operator(email, Password, secret,
            [.. completed.GetProperty("recoveryCodes").EnumerateArray().Select(item => item.GetString()!)]);
    }

    public async Task<AdminBrowser> SignedInAsync(Operator user)
    {
        var browser = await PasswordDoneAsync(user);
        await browser.ExpectAsync(HttpStatusCode.OK, "auth/verify-code", new { code = Clock.Code(user.Secret) });
        Clock.Advance(TimeSpan.FromMinutes(1));
        return browser;
    }

    public async Task<AdminBrowser> PasswordDoneAsync(Operator user)
    {
        var browser = Browser();
        await browser.ExpectAsync(HttpStatusCode.OK, "auth/sign-in", new { email = user.Email, password = user.Password });
        return browser;
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();
}

internal sealed class AdminBrowser(HttpClient client)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    /// <summary>The token of the last session cookie this browser received.</summary>
    public string? Token { get; private set; }

    public IReadOnlyList<string> LastSetCookies { get; private set; } = [];

    public async Task<string> CsrfTokenAsync()
    {
        using var response = await client.GetAsync(new Uri(AdminApi.Base + "auth/csrf", UriKind.Relative), CancellationToken);
        Keep(response);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        return body.GetProperty("token").GetString()!;
    }

    public Task<HttpResponseMessage> RawGetAsync(string path) =>
        client.GetAsync(new Uri(AdminApi.Base + path, UriKind.Relative), CancellationToken);

    public async Task<JsonElement> GetAsync(string path)
    {
        using var response = await RawGetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
    }

    public async Task<HttpStatusCode> StatusAsync(string path)
    {
        using var response = await RawGetAsync(path);
        return response.StatusCode;
    }

    /// <summary>Posts as the portal does: with a CSRF token fetched for the current session.</summary>
    public async Task<HttpResponseMessage> PostAsync(string path, object? body = null) =>
        await PostAsync(path, body, await CsrfTokenAsync(), AdminApi.Origin);

    public Task<HttpResponseMessage> PostAsync(
        string path, object? body, string? csrfToken, string? origin, string? forwardedFor = null) =>
        SendAsync(HttpMethod.Post, path, body, csrfToken, origin, forwardedFor);

    public async Task<HttpResponseMessage> PutAsync(string path, object? body) =>
        await SendAsync(HttpMethod.Put, path, body, await CsrfTokenAsync(), AdminApi.Origin);

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string path, object? body, string? csrfToken, string? origin, string? forwardedFor = null)
    {
        using var request = new HttpRequestMessage(method, AdminApi.Base + path);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        if (csrfToken is not null)
            request.Headers.Add("X-CSRF-Token", csrfToken);
        if (origin is not null)
            request.Headers.Add("Origin", origin);
        if (forwardedFor is not null)
            request.Headers.Add("X-Forwarded-For", forwardedFor);

        var response = await client.SendAsync(request, CancellationToken);
        Keep(response);
        return response;
    }

    public async Task<JsonElement> ExpectAsync(HttpStatusCode expected, string path, object? body = null)
    {
        using var response = await PostAsync(path, body);
        var text = await response.Content.ReadAsStringAsync(CancellationToken);
        Assert.True(response.StatusCode == expected, $"{path}: {(int)response.StatusCode} {text}");
        return text.Length == 0 ? default : JsonElement.Parse(text);
    }

    /// <summary>Posts a request that must be refused with this error code.</summary>
    public async Task RefusedAsync(HttpStatusCode expected, string code, string path, object? body = null) =>
        Assert.Equal(code, (await ExpectAsync(expected, path, body)).GetProperty("code").GetString());

    private void Keep(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var cookies))
            return;

        LastSetCookies = [.. cookies];
        const string prefix = "__Host-origin-admin=";
        if (LastSetCookies.FirstOrDefault(cookie => cookie.StartsWith(prefix, StringComparison.Ordinal)) is { } session)
            Token = session[prefix.Length..session.IndexOf(';', StringComparison.Ordinal)];
    }
}
