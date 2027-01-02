using System.Net;
using Microsoft.AspNetCore.Hosting;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Notification;
using Origin.WebApi.IntegrationTests.Operations;

namespace Origin.WebApi.IntegrationTests.Identity;

/// <summary>US-001-AC07, and signing in with providers while codes by email are off, which is the default.</summary>
public sealed class ConsumerEmailCodesOffTests(DatabaseFixture database) : ConsumerTest(database), IDisposable
{
    private const string Finish = "/sign-in/finish";
    private const string Done = "/sign-in/done";

    private readonly FakeProviders _providers = new();

    public void Dispose() => _providers.Dispose();

    private protected override bool EmailCodes => false;

    private protected override void Configure(IWebHostBuilder builder) =>
        _providers.SetUp(builder, "google", "line", "facebook", "microsoft");

    [Fact]
    public async Task NoCodeIsSentOrAcceptedAlsoNotOneThatWasSentBefore()
    {
        var newEmail = $"new-{Run}@example.test";
        var guest = Api.Visitor();
        var consumer = await OpenedAsync("line", new Person("line-1"));
        await using (var earlier = new AdminApi(Database.App, Api.Clock, builder =>
        {
            Configure(builder);
            builder.UseSetting(CodesKey, "true");
        }))
        {
            var asked = earlier.Visitor();
            await asked.RequestCodeAsync(Email);
            guest.Receive(ConsumerBrowser.CodeCookie, asked.Cookie(ConsumerBrowser.CodeCookie)!);
            var changing = earlier.Visitor();
            changing.Receive(ConsumerBrowser.SessionCookie, consumer.Cookie(ConsumerBrowser.SessionCookie)!);
            await changing.ExpectAsync(HttpStatusCode.Accepted, "email/code", new { email = newEmail });
            consumer.Receive(ConsumerBrowser.CodeCookie, changing.Cookie(ConsumerBrowser.CodeCookie)!);
        }

        var signInCode = await ReadCodeAsync(Email);
        var changeCode = Assert.Single(await CodesAsync(newEmail));
        var before = await StoredAsync();

        await RefusedAsync(guest, "sign-in/code", new { email = Email });
        await RefusedAsync(guest, "sign-in/verify", new { code = signInCode });
        await RefusedAsync(consumer, "email/code", new { email = newEmail });
        await RefusedAsync(consumer, "email/verify", new { code = changeCode });

        var signIn = await guest.GetAsync("sign-in");
        Assert.False(signIn.GetProperty("emailCodes").GetBoolean());
        Assert.Null(signIn.Text("code"));
        Assert.False(await guest.IsSignedInAsync());
        Assert.Equal(before, await StoredAsync());
        await RunWorkerAsync();
        Assert.Single(await Mailbox.ReadAsync(Database.Mailpit, Email));
        Assert.Single(await Mailbox.ReadAsync(Database.Mailpit, newEmail));
    }

    [Fact]
    public async Task AnEmailIsNoWayInSoTheLastProviderStaysConnected()
    {
        var google = new Person("google-1", ("email", Email), ("email_verified", true));
        var browser = await OpenedAsync("google", google);
        Assert.Equal(["line", "facebook", "google", "microsoft"], await NamesAsync(browser, "sign-in"));
        var session = await browser.GetAsync("session");
        Assert.Equal(Email, session.Text("email"));
        Assert.False(session.GetProperty("emailCodes").GetBoolean());

        Assert.Equal("last_way_in", await browser.DisconnectAsync("google"));

        // With two, either one alone signs in to the same account.
        await ConnectAsync(browser, "line", new Person("line-1"));
        foreach (var (provider, person) in new[] { ("google", google), ("line", new Person("line-1")) })
        {
            var later = Api.Visitor();
            Assert.Equal(Done, await _providers.ReturnAsync(later, provider, person));
            Assert.Equal(["line", "google"], await NamesAsync(later, "session"));
        }

        Assert.Null(await browser.DisconnectAsync("google"));
        Assert.Equal("last_way_in", await browser.DisconnectAsync("line"));
    }

    [Fact]
    public async Task AConfirmedEmailWithAnAccountLeadsToThatAccountOrToANewOneWithoutAnEmail()
    {
        var google = new Person("google-1", ("email", Email), ("email_verified", true));
        await OpenedAsync("google", google);

        // Signing in with a provider of that account, and connecting there.
        var owner = Api.Visitor();
        await ReturnWithTakenEmailAsync(owner, "microsoft-1");
        Assert.Equal(Finish, await _providers.ReturnAsync(owner, "google", google));
        await owner.ExpectAsync(HttpStatusCode.NoContent, "providers");
        Assert.Equal(["google", "microsoft"], await NamesAsync(owner, "session"));

        var other = Api.Visitor();
        await ReturnWithTakenEmailAsync(other, "microsoft-2");
        await other.ExpectAsync(HttpStatusCode.Created, "accounts", new { withoutEmail = true });

        Assert.Null((await other.GetAsync("session")).Text("email"));
        Assert.Equal(["microsoft"], await NamesAsync(other, "session"));
        Assert.Equal(Email, (await owner.GetAsync("session")).Text("email"));
        Assert.Equal(["google", "microsoft"], await NamesAsync(owner, "session"));
        Assert.Equal("2", await ScalarAsync("SELECT count(*)::text FROM identity.consumers"));
    }

    [Fact]
    public async Task WithoutAConfirmedEmailTheAccountOpensWithoutOne()
    {
        var browser = Api.Visitor();
        Assert.Equal(Finish, await _providers.ReturnAsync(
            browser, "google", new Person("google-1", ("email", Email), ("email_verified", false))));

        await RefusedAsync(browser, "sign-in/code", new { email = Email, withProvider = true });
        // The attempt still waits after the refusal.
        await browser.ExpectAsync(HttpStatusCode.Created, "accounts");

        Assert.Null((await browser.GetAsync("session")).Text("email"));
    }

    private static Task RefusedAsync(ConsumerBrowser browser, string path, object body) =>
        browser.RefusedAsync(HttpStatusCode.Forbidden, "email_codes_off", path, body);

    private async Task<ConsumerBrowser> OpenedAsync(string provider, Person person)
    {
        var browser = Api.Visitor();
        Assert.Equal(Finish, await _providers.ReturnAsync(browser, provider, person));
        await browser.ExpectAsync(HttpStatusCode.Created, "accounts");
        return browser;
    }

    private async Task ConnectAsync(ConsumerBrowser browser, string provider, Person person)
    {
        Assert.Equal(Finish, await _providers.ReturnAsync(browser, provider, person));
        await browser.ExpectAsync(HttpStatusCode.NoContent, "providers");
    }

    private async Task ReturnWithTakenEmailAsync(ConsumerBrowser browser, string subject)
    {
        Assert.Equal(Finish, await _providers.ReturnAsync(
            browser, "microsoft", new Person(subject, ("email", Email), ("xms_edov", true))));
        Assert.True((await browser.GetAsync("sign-in")).GetProperty("pendingProvider").GetProperty("emailHasAccount").GetBoolean());
        await browser.RefusedAsync(HttpStatusCode.Conflict, "email_taken", "accounts");
    }

    private static async Task<IEnumerable<string?>> NamesAsync(ConsumerBrowser browser, string path) =>
        (await browser.GetAsync(path)).GetProperty("providers").EnumerateArray().Select(name => name.GetString()).ToList();

    /// <summary>Everything that a code could change.</summary>
    private async Task<string> StoredAsync() => string.Join('\n', await QueryAsync("""
        SELECT to_jsonb(row)::text FROM identity.consumers row
        UNION ALL SELECT to_jsonb(row)::text FROM identity.consumer_codes row
        UNION ALL SELECT to_jsonb(row)::text FROM identity.consumer_code_counts row
        UNION ALL SELECT id::text FROM identity.outbox_messages
        ORDER BY 1
        """));
}
