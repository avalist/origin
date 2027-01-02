using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Telemetry;

namespace Origin.WebApi.IntegrationTests.Identity;

/// <summary>US-072, and US-003 for providers: from the consumer API to a provider and back.</summary>
public sealed class ConsumerProviderTests(DatabaseFixture database) : ConsumerTest(database), IDisposable
{
    private const string Finish = "/sign-in/finish";
    private const string Done = "/sign-in/done";
    private const string Failed = "/sign-in?problem=provider_failed";

    private readonly FakeProviders _providers = new();

    public void Dispose() => _providers.Dispose();

    private protected override void Configure(IWebHostBuilder builder) =>
        _providers.SetUp(builder, "google", "line", "facebook", "microsoft");

    [Theory]
    [InlineData("google", "email_verified", true)]
    [InlineData("microsoft", "xms_edov", true)]
    [InlineData("line", "email_verified", false)]
    [InlineData("facebook", "email_verified", false)]
    public async Task AProviderOpensAnAccountAfterThePersonDecidesAndLaterSignsInToIt(string provider, string proof, bool counts)
    {
        var email = counts ? Email : null;
        var browser = Api.Visitor();

        Assert.Equal(Finish, await ReturnAsync(browser, provider, new Person("user-1", ("email", Email.ToUpperInvariant()), (proof, true))));

        Assert.False(await browser.IsSignedInAsync());
        Assert.Equal("0", await ScalarAsync("SELECT count(*)::text FROM identity.consumers"));
        var pending = (await browser.GetAsync("sign-in")).GetProperty("pendingProvider");
        Assert.Equal((provider, email), (pending.Text("provider"), pending.Text("email")));
        await browser.ExpectAsync(HttpStatusCode.Created, "accounts");
        Assert.Null(browser.Cookie(ConsumerBrowser.ProviderCookie));
        await AssertAccountAsync(browser, email, provider);

        // The same person with another email, and somebody else.
        var later = Api.Visitor();
        Assert.Equal(Done, await ReturnAsync(later, provider, new Person("user-1", ("email", "changed@example.test"), (proof, true))));
        await AssertAccountAsync(later, email, provider);
        Assert.Equal(Finish, await ReturnAsync(Api.Visitor(), provider, new Person("user-2")));
        Assert.Equal("1", await ScalarAsync("SELECT count(*)::text FROM identity.consumers"));
    }

    [Fact]
    public async Task AnUnconfirmedEmailIsNotUsedButOneCanBeConfirmedByCode()
    {
        var person = new Person("user-1", ("email", $"unchecked-{Run}@example.test"), ("email_verified", false));
        var browser = Api.Visitor();
        await ReturnAsync(browser, "google", person);
        Assert.Null((await browser.GetAsync("sign-in")).GetProperty("pendingProvider").Text("email"));

        await browser.ExpectAsync(HttpStatusCode.Accepted, "sign-in/code", new { email = Email, withProvider = true });
        var answer = await VerifyAsync(browser, await ReadCodeAsync(Email));

        Assert.True(answer.GetProperty("opened").GetBoolean());
        Assert.False(answer.GetProperty("canConnect").GetBoolean());
        Assert.Null(browser.Cookie(ConsumerBrowser.ProviderCookie));
        await AssertAccountAsync(browser, Email, "google");
        // Either one alone signs in to the same account.
        var byProvider = Api.Visitor();
        Assert.Equal(Done, await ReturnAsync(byProvider, "google", person));
        await AssertAccountAsync(byProvider, Email, "google");
        await AssertAccountAsync(await SignedInAsync(Email), Email, "google");
        Assert.Equal("1", await ScalarAsync("SELECT count(*)::text FROM identity.consumers"));
    }

    [Fact]
    public async Task AConfirmedEmailWithAnAccountOpensNoSecondOneAndConnectsOnlyWhenAsked()
    {
        await SignedInAsync(Email);
        var used = await CodesAsync(Email);
        var person = new Person("user-1", ("email", Email), ("email_verified", true));
        var browser = Api.Visitor();
        await ReturnAsync(browser, "google", person);

        Assert.True((await browser.GetAsync("sign-in")).GetProperty("pendingProvider").GetProperty("emailHasAccount").GetBoolean());
        await browser.RefusedAsync(HttpStatusCode.Conflict, "email_taken", "accounts");
        await browser.ExpectAsync(HttpStatusCode.Accepted, "sign-in/code", new { email = Email, withProvider = true });
        var answer = await VerifyAsync(browser, await ReadCodeAsync(Email, [.. used]));
        Assert.False(answer.GetProperty("opened").GetBoolean());
        Assert.True(answer.GetProperty("canConnect").GetBoolean());
        await AssertAccountAsync(browser, Email);

        await browser.ExpectAsync(HttpStatusCode.NoContent, "providers");

        await AssertAccountAsync(browser, Email, "google");
        Assert.Equal(Done, await ReturnAsync(Api.Visitor(), "google", person));
        Assert.Equal("1", await ScalarAsync("SELECT count(*)::text FROM identity.consumers"));
    }

    [Fact]
    public async Task AProviderBelongsToOneAccountAndAnAccountHasOneOfEach()
    {
        var other = await OpenedAsync("line", "line-of-other");
        var browser = await OpenedAsync("google", "google-1");

        // Of another account: refused on the way back, and also if it was taken while this person decided.
        Assert.Equal("/account?problem=provider_taken", await ReturnAsync(browser, "line", new Person("line-of-other")));
        Assert.Equal(Finish, await ReturnAsync(browser, "facebook", new Person("facebook-1")));
        Assert.Equal(Finish, await ReturnAsync(other, "facebook", new Person("facebook-1")));
        await other.ExpectAsync(HttpStatusCode.NoContent, "providers");
        await browser.RefusedAsync(HttpStatusCode.Conflict, "provider_taken", "providers");
        Assert.Equal(Finish, await ReturnAsync(browser, "google", new Person("google-2")));
        await browser.RefusedAsync(HttpStatusCode.Conflict, "provider_already_connected", "providers");

        await AssertAccountAsync(browser, null, "google");
        await AssertAccountAsync(other, null, "line", "facebook");
    }

    [Fact]
    public async Task OfTwoRemovalsAtTheSameMomentOneWayInIsLeft()
    {
        var browser = await OpenedAsync("google", "google-1");
        Assert.Equal("last_way_in", await browser.DisconnectAsync("google"));
        await ReturnAsync(browser, "line", new Person("line-1"));
        await browser.ExpectAsync(HttpStatusCode.NoContent, "providers");

        var answers = await Task.WhenAll(browser.DisconnectAsync("google"), browser.DisconnectAsync("line"));

        Assert.Equal([null, "last_way_in"], answers.Order());
        Assert.Equal("1", await ScalarAsync("SELECT count(*)::text FROM identity.consumer_logins"));
        Assert.Equal("provider_unknown", await browser.DisconnectAsync("myspace"));
    }

    [Fact]
    public async Task ConnectingAndDisconnectingNeedAFreshSignIn()
    {
        var browser = await OpenedAsync("google", "google-1");
        Api.Clock.Advance(TimeSpan.FromMinutes(16));
        await ReturnAsync(browser, "line", new Person("line-1"));

        await browser.RefusedAsync(HttpStatusCode.Forbidden, "sign_in_not_fresh", "providers");
        Assert.Equal("sign_in_not_fresh", await browser.DisconnectAsync("google"));

        // The provider that waits is kept while the person signs in again.
        Assert.Equal(Finish, await ReturnAsync(browser, "google", new Person("google-1")));
        await browser.ExpectAsync(HttpStatusCode.NoContent, "providers");
        Assert.Null(await browser.DisconnectAsync("google"));
        await AssertAccountAsync(browser, null, "line");
    }

    [Theory]
    [InlineData("google", ProviderAnswer.Cancelled)]
    [InlineData("facebook", ProviderAnswer.Cancelled)]
    [InlineData("google", ProviderAnswer.Error)]
    [InlineData("google", ProviderAnswer.OtherState)]
    [InlineData("google", ProviderAnswer.OtherKey)]
    [InlineData("line", ProviderAnswer.OtherKey)]
    [InlineData("google", ProviderAnswer.OtherAudience)]
    [InlineData("google", ProviderAnswer.OtherNonce)]
    [InlineData("microsoft", ProviderAnswer.OtherTenant)]
    [InlineData("facebook", ProviderAnswer.RefusedCode)]
    public async Task ACancelledFailedOrForgedAnswerSignsNobodyIn(string provider, ProviderAnswer answer)
    {
        await OpenedAsync(provider, "user-1");
        var browser = Api.Visitor();

        var page = await ReturnAsync(browser, provider, new Person("user-1"), answer);

        Assert.Equal(answer == ProviderAnswer.Cancelled ? "/sign-in?problem=provider_cancelled" : Failed, page);
        Assert.False(await browser.IsSignedInAsync());
        Assert.Null(browser.Cookie(ConsumerBrowser.ProviderCookie));
        // Other ways still work.
        Assert.Equal(Done, await ReturnAsync(browser, provider, new Person("user-1")));
    }

    [Fact]
    public async Task AnAnswerWorksOnlyInTheBrowserThatStarted()
    {
        await OpenedAsync("google", "user-1");
        var start = await Api.Visitor().FollowAsync("providers/google/start");
        var victim = Api.Visitor();

        Assert.Equal(Failed, await victim.FollowAsync(_providers.Answer("google", start, new Person("user-1"))));

        Assert.False(await victim.IsSignedInAsync());
    }

    [Fact]
    public async Task AWaitingProviderEndsAfterTenMinutesOrWhenSomebodyElseAsksForACode()
    {
        var late = Api.Visitor();
        await ReturnAsync(late, "google", new Person("user-1"));
        Api.Clock.Advance(TimeSpan.FromMinutes(10));
        Assert.Equal(JsonValueKind.Null, (await late.GetAsync("sign-in")).GetProperty("pendingProvider").ValueKind);
        await late.RefusedAsync(HttpStatusCode.Conflict, "provider_attempt_ended", "accounts");
        await late.RefusedAsync(HttpStatusCode.Conflict, "provider_attempt_ended", "sign-in/code", new { email = Email, withProvider = true });

        var shared = Api.Visitor();
        await ReturnAsync(shared, "google", new Person("user-1"));
        await shared.RequestCodeAsync(Email);
        Assert.Null(shared.Cookie(ConsumerBrowser.ProviderCookie));
        await VerifyAsync(shared, await ReadCodeAsync(Email));
        await AssertAccountAsync(shared, Email);

        // Nobody can write the cookie themselves.
        var forger = Api.Visitor();
        forger.Receive(ConsumerBrowser.ProviderCookie, "forged");
        await forger.RefusedAsync(HttpStatusCode.Conflict, "provider_attempt_ended", "accounts");
    }

    [Fact]
    public async Task WhileAccountsArePausedConnectedProvidersStillSignInAndCanBeDisconnected()
    {
        var browser = await OpenedAsync("google", "google-1");
        await ReturnAsync(browser, "line", new Person("line-1"));
        await browser.ExpectAsync(HttpStatusCode.NoContent, "providers");
        await Operator.PauseAsync("consumer_accounts");

        Assert.Equal(Done, await ReturnAsync(browser, "google", new Person("google-1")));
        Assert.Equal(Finish, await ReturnAsync(browser, "facebook", new Person("facebook-1")));
        await browser.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", "providers");
        Assert.Null(await browser.DisconnectAsync("line"));
        var visitor = Api.Visitor();
        await ReturnAsync(visitor, "line", new Person("line-1"));
        await visitor.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", "accounts");

        Assert.Equal("1", await ScalarAsync("SELECT count(*)::text FROM identity.consumers"));
    }

    [Fact]
    public async Task OnlyProvidersThatAreSetUpAreOfferedAndOneThatIsDownLeadsBack()
    {
        var gone = new FakeProviders();
        gone.Dispose();
        await using var api = new AdminApi(Database.App, configure: builder => gone.SetUp(builder, "line"));
        var browser = api.Visitor();

        Assert.Equal(["line"], (await browser.GetAsync("sign-in")).GetProperty("providers").EnumerateArray().Select(name => name.GetString()));
        using var unknown = await browser.RawGetAsync("providers/google/start");
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(Failed, await browser.FollowAsync("providers/line/start"));
    }

    [Theory]
    [InlineData("ConsumerProviders:Google:ClientSecret", "", "Development")]
    [InlineData(ApiSecurityExtensions.StorefrontOriginKey, "", "Development")]
    [InlineData("ConsumerProviders:Google:ClientId", "origin-test", "Staging")]
    public async Task TheApiDoesNotStartWithAnUnsafeProvider(string key, string value, string environment)
    {
        await using var api = new AdminApi(Database.App, configure: builder =>
        {
            _providers.SetUp(builder, "google");
            builder.UseSetting(key, value).UseEnvironment(environment);
        });

        var exception = Assert.ThrowsAny<InvalidOperationException>(() => api.Services);
        Assert.Contains("ConsumerProviders", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheCookiesAreHiddenFromScriptsAndNothingElseHoldsWhoSignedIn()
    {
        const string subject = "subject-that-nobody-may-read";
        using var sink = new OtlpSink();
        await using var api = new AdminApi(Database.App, Api.Clock, builder =>
        {
            Configure(builder);
            builder.UseSetting("Logging:LogLevel:Default", "Trace")
                .UseSetting("OTEL_EXPORTER_OTLP_ENDPOINT", sink.Endpoint)
                .UseSetting("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");
        });
        var browser = api.Visitor();
        using var started = await browser.RawGetAsync("providers/google/start");
        var cookies = started.Headers.GetValues("Set-Cookie").ToList();
        var person = new Person(subject, ("email", Email), ("email_verified", true));
        using var returned = await browser.RawGetAsync(
            _providers.Answer("google", started.Headers.Location!.OriginalString, person));
        cookies.AddRange(returned.Headers.GetValues("Set-Cookie"));
        var pending = browser.Cookie(ConsumerBrowser.ProviderCookie)!;
        // State, nonce and the waiting provider. The others delete the first two again.
        Assert.Equal(3, cookies.Count(cookie => !cookie.Contains("1970", StringComparison.Ordinal)));
        Assert.All(cookies, cookie =>
        {
            Assert.StartsWith("__Host-origin-", cookie, StringComparison.Ordinal);
            foreach (var attribute in (string[])["; path=/;", "; secure", "; samesite=lax", "; httponly"])
                Assert.Contains(attribute, cookie, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("domain=", cookie, StringComparison.OrdinalIgnoreCase);
        });
        await browser.ExpectAsync(HttpStatusCode.Created, "accounts");
        await ReturnAsync(browser, "facebook", new Person(subject));
        await ReturnAsync(api.Visitor(), "google", person, ProviderAnswer.OtherKey);
        // This error names the person, as some of Microsoft's do.
        await ReturnAsync(api.Visitor(), "microsoft", person, ProviderAnswer.Error);
        Assert.True(api.Services.GetRequiredService<TracerProvider>().ForceFlush());
        Assert.True(api.Services.GetRequiredService<MeterProvider>().ForceFlush());
        Assert.True(api.Services.GetRequiredService<LoggerProvider>().ForceFlush());

        var stored = string.Join('\n', await QueryAsync("""
            SELECT to_jsonb(row)::text FROM identity.outbox_messages row
            UNION ALL SELECT to_jsonb(row)::text FROM audit.records row
            UNION ALL SELECT to_jsonb(row)::text FROM identity.consumer_sessions row
            """));
        Assert.Contains("Signing in with microsoft failed", sink.Received("logs"), StringComparison.Ordinal);
        Assert.Contains("provider_failed", sink.Received("metrics"), StringComparison.Ordinal);
        Assert.NotEmpty(_providers.Tokens);
        foreach (var secret in (string[])[subject, Email, pending, browser.Cookie(ConsumerBrowser.SessionCookie)!, .. _providers.Tokens])
        {
            foreach (var text in (string[])[sink.Received("traces"), sink.Received("logs"), sink.Received("metrics"), stored])
                Assert.DoesNotContain(secret, text, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Goes to a provider, signs in there and comes back. Gives the page to which the person is led.</summary>
    private async Task<string> ReturnAsync(
        ConsumerBrowser browser, string provider, Person person, ProviderAnswer answer = ProviderAnswer.Right) =>
        await browser.FollowAsync(
            _providers.Answer(provider, await browser.FollowAsync($"providers/{provider}/start"), person, answer));

    /// <summary>The browser of somebody who opened an account with a provider, without an email.</summary>
    private async Task<ConsumerBrowser> OpenedAsync(string provider, string subject)
    {
        var browser = Api.Visitor();
        Assert.Equal(Finish, await ReturnAsync(browser, provider, new Person(subject)));
        await browser.ExpectAsync(HttpStatusCode.Created, "accounts");
        return browser;
    }

    private static async Task AssertAccountAsync(ConsumerBrowser browser, string? email, params string[] providers)
    {
        var session = await browser.GetAsync("session");
        Assert.Equal(email, session.Text("email"));
        Assert.Equal(providers, session.GetProperty("providers").EnumerateArray().Select(name => name.GetString()));
    }
}
