using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Origin.WebApi.IntegrationTests.Identity;

/// <summary>What a provider, or somebody who pretends to be one, answers.</summary>
public enum ProviderAnswer
{
    Right,
    Cancelled,
    Error,
    OtherState,
    OtherKey,
    OtherAudience,
    OtherNonce,
    OtherTenant,
    RefusedCode
}

/// <summary>Somebody with an account at a provider.</summary>
/// <param name="Claims">More claims of the ID token, such as the email.</param>
internal sealed record Person(string Subject, params (string Name, object Value)[] Claims);

/// <summary>
/// Google, LINE, Facebook and Microsoft on a local port, with keys of their own. Their pages are skipped: a test says
/// who signed in there. HttpListener creates no activities, so it does not appear in traces.
/// </summary>
internal sealed class FakeProviders : IDisposable
{
    private const string ClientId = "origin-test";
    private const string Secret = "0123456789abcdef0123456789abcdef";
    private const string Tenant = "9188040d-6c67-4c5b-b112-36a304b66dad";

    private readonly HttpListener _listener = new();
    private readonly RSA _rsa = RSA.Create(2048);
    private readonly RSA _otherRsa = RSA.Create(2048);
    private readonly ConcurrentDictionary<string, Attempt> _attempts = new();
    private readonly string _address;
    private readonly Task _serving;

    public FakeProviders()
    {
        using (var probe = new TcpListener(IPAddress.Loopback, 0))
        {
            probe.Start();
            _address = $"http://127.0.0.1:{((IPEndPoint)probe.LocalEndpoint).Port}";
        }

        _listener.Prefixes.Add(_address + "/");
        _listener.Start();
        _serving = ServeAsync();
    }

    /// <summary>The ID and access tokens that were given out.</summary>
    public ConcurrentQueue<string> Tokens { get; } = new();

    public void SetUp(IWebHostBuilder builder, params string[] names)
    {
        foreach (var name in names)
        {
            builder.UseSetting($"ConsumerProviders:{name}:ClientId", ClientId)
                .UseSetting($"ConsumerProviders:{name}:ClientSecret", Secret)
                .UseSetting($"ConsumerProviders:{name}:Authority", $"{_address}/{name}");
        }
    }

    /// <summary>Lets a person sign in at the address to which the API led, and gives the path to which they return.</summary>
    public string Answer(string provider, string address, Person person, ProviderAnswer answer = ProviderAnswer.Right)
    {
        var uri = new Uri(address);
        Assert.Equal($"{_address}/{provider}/authorize", uri.GetLeftPart(UriPartial.Path));
        var query = QueryHelpers.ParseQuery(uri.Query).ToDictionary(item => item.Key, item => item.Value.ToString());
        Assert.Equal("code", query["response_type"]);
        Assert.Equal("S256", query["code_challenge_method"]);
        Assert.Equal(ClientId, query["client_id"]);
        // The storefront, and not the API that answered.
        var returnTo = $"{ConsumerBrowser.Origin}{ConsumerBrowser.Base}providers/{provider}/callback";
        Assert.Equal(returnTo, query["redirect_uri"]);

        var back = new Dictionary<string, string?>
        {
            ["state"] = answer == ProviderAnswer.OtherState ? "x" + query["state"] : query["state"]
        };
        if (answer is ProviderAnswer.Cancelled or ProviderAnswer.Error)
        {
            back["error"] = answer == ProviderAnswer.Cancelled ? "access_denied" : "server_error";
            // As Microsoft does.
            back["error_description"] = $"The account {person.Subject} cannot sign in.";
        }
        else
        {
            var code = Guid.NewGuid().ToString("N");
            _attempts[code] = new Attempt(provider, person, answer, query["code_challenge"], returnTo, query.GetValueOrDefault("nonce"));
            back["code"] = code;
        }

        return QueryHelpers.AddQueryString($"providers/{provider}/callback", back);
    }

    /// <summary>Goes to a provider, signs in there and comes back. Gives the page to which the person is led.</summary>
    internal async Task<string> ReturnAsync(
        ConsumerBrowser browser, string provider, Person person, ProviderAnswer answer = ProviderAnswer.Right) =>
        await browser.FollowAsync(
            Answer(provider, await browser.FollowAsync($"providers/{provider}/start"), person, answer));

    public void Dispose()
    {
        _listener.Close();
        _serving.Wait(TimeSpan.FromSeconds(5));
        _rsa.Dispose();
        _otherRsa.Dispose();
    }

    private async Task ServeAsync()
    {
        while (_listener.IsListening)
        {
            try
            {
                var context = await _listener.GetContextAsync();
                using var reader = new StreamReader(context.Request.InputStream);
                var answer = Reply(context.Request, await reader.ReadToEndAsync());
                context.Response.StatusCode = answer is null ? 400 : 200;
                context.Response.ContentType = "application/json";
                await context.Response.OutputStream.WriteAsync(
                    JsonSerializer.SerializeToUtf8Bytes(answer ?? new Dictionary<string, object> { ["error"] = "invalid_grant" }));
                context.Response.Close();
            }
            catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException)
            {
                return;
            }
        }
    }

    private Dictionary<string, object>? Reply(HttpListenerRequest request, string body)
    {
        var path = request.Url!.AbsolutePath.Trim('/').Split('/', 2);
        return path[1] switch
        {
            ".well-known/openid-configuration" => new()
            {
                ["issuer"] = Issuer(path[0], "{tenantid}"),
                ["authorization_endpoint"] = $"{_address}/{path[0]}/authorize",
                ["token_endpoint"] = $"{_address}/{path[0]}/token",
                ["jwks_uri"] = $"{_address}/{path[0]}/keys"
            },
            "keys" => new() { ["keys"] = (object[])[PublicKey()] },
            "token" => Redeem(path[0], QueryHelpers.ParseQuery(body).ToDictionary(item => item.Key, item => item.Value.ToString())),
            // Only Facebook is asked for it. The access token is the code.
            "userinfo" => QueryHelpers.ParseQuery(request.Url.Query) is var query && query["fields"] == "id"
                && _attempts.TryGetValue(query["access_token"].ToString(), out var attempt)
                    ? new() { ["id"] = attempt.Person.Subject }
                    : null,
            _ => null
        };
    }

    /// <summary>Checks everything that a real provider checks before it gives tokens.</summary>
    private Dictionary<string, object>? Redeem(string provider, Dictionary<string, string> form)
    {
        if (!_attempts.TryGetValue(form["code"], out var attempt) || attempt.Provider != provider
            || attempt.Answer == ProviderAnswer.RefusedCode
            || form["client_id"] != ClientId || form["client_secret"] != Secret || form["redirect_uri"] != attempt.ReturnTo
            || WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(form["code_verifier"]))) != attempt.Challenge)
            return null;

        Dictionary<string, object> tokens = new() { ["access_token"] = form["code"], ["token_type"] = "Bearer", ["expires_in"] = 3600 };
        Tokens.Enqueue(form["code"]);
        if (provider != "facebook")
        {
            var token = IdToken(attempt);
            Tokens.Enqueue(token);
            tokens["id_token"] = token;
        }

        return tokens;
    }

    private string IdToken(Attempt attempt)
    {
        var now = DateTimeOffset.UtcNow;
        Dictionary<string, object> claims = new()
        {
            ["iss"] = Issuer(attempt.Provider, attempt.Answer == ProviderAnswer.OtherTenant ? "another-tenant" : Tenant),
            ["aud"] = attempt.Answer == ProviderAnswer.OtherAudience ? "another-app" : ClientId,
            ["sub"] = attempt.Person.Subject,
            ["iat"] = now.ToUnixTimeSeconds(),
            ["exp"] = now.AddHours(1).ToUnixTimeSeconds(),
            ["nonce"] = attempt.Answer == ProviderAnswer.OtherNonce ? "another" : attempt.Nonce!
        };
        if (attempt.Provider == "microsoft")
            claims["tid"] = Tenant;
        foreach (var (name, value) in attempt.Person.Claims)
            claims[name] = value;

        var isOther = attempt.Answer == ProviderAnswer.OtherKey;
        var secret = isOther ? Secret.Replace('0', 'x') : Secret;
        var rsa = isOther ? _otherRsa : _rsa;
        SigningCredentials credentials = attempt.Provider == "line"
            ? new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), SecurityAlgorithms.HmacSha256)
            : new(new RsaSecurityKey(rsa) { KeyId = "key" }, SecurityAlgorithms.RsaSha256);
        return new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }
            .CreateToken(JsonSerializer.Serialize(claims), credentials);
    }

    private string Issuer(string provider, string tenant) =>
        provider == "microsoft" ? $"{_address}/microsoft/{tenant}/v2.0" : $"{_address}/{provider}";

    private Dictionary<string, string> PublicKey()
    {
        var key = _rsa.ExportParameters(includePrivateParameters: false);
        return new()
        {
            ["kty"] = "RSA",
            ["use"] = "sig",
            ["kid"] = "key",
            ["n"] = WebEncoders.Base64UrlEncode(key.Modulus!),
            ["e"] = WebEncoders.Base64UrlEncode(key.Exponent!)
        };
    }

    private sealed record Attempt(
        string Provider, Person Person, ProviderAnswer Answer, string Challenge, string ReturnTo, string? Nonce);
}
