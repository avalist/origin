using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Infrastructure;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Identity;

public sealed class SignInTests(DatabaseFixture database) : DatabaseTest(database)
{
    private const string Failed = "sign_in_failed";

    [Fact]
    public async Task ANewOperatorCompletesSetupAndTheSetupCodeStopsWorking()
    {
        await using var api = new AdminApi(Database.App);
        var code = await api.AddAsync();
        var browser = api.Browser();

        var started = await browser.ExpectAsync(
            HttpStatusCode.OK, "auth/setup", new { email = "operator@example.test", setupCode = code });
        var first = await browser.GetAsync("auth/enrollment");
        var second = await browser.GetAsync("auth/enrollment");
        var secret = first.GetProperty("secret").GetString()!;
        var completed = await browser.ExpectAsync(
            HttpStatusCode.OK, "auth/enrollment", new { code = api.Clock.Code(secret), password = AdminApi.Password });

        Assert.Equal("setup", started.GetProperty("stage").GetString());
        Assert.Equal(secret, second.GetProperty("secret").GetString());
        Assert.True(first.GetProperty("needsPassword").GetBoolean());
        Assert.StartsWith("otpauth://totp/Coffee%20Collective:", first.GetProperty("uri").GetString(), StringComparison.Ordinal);
        Assert.Equal("active", completed.GetProperty("stage").GetString());
        Assert.Equal(10, completed.GetProperty("recoveryCodes").EnumerateArray().Select(item => item.GetString()).Distinct().Count());
        Assert.Equal(HttpStatusCode.OK, await browser.StatusAsync("audit-records"));
        await api.Browser().RefusedAsync(HttpStatusCode.Unauthorized, Failed, "auth/setup",
            new { email = "operator@example.test", setupCode = code });
        Assert.Equal(["operator.authenticator_enrolled", "operator.signed_in"], await ActionsAsync("operator.%e%"));
    }

    [Fact]
    public async Task AnInterruptedSetupCanStartAgainUntilTheCodeExpires()
    {
        await using var api = new AdminApi(Database.App);
        var code = await api.AddAsync();
        var body = new { email = "operator@example.test", setupCode = code };

        await api.Browser().ExpectAsync(HttpStatusCode.OK, "auth/setup", body);
        await api.Browser().ExpectAsync(HttpStatusCode.OK, "auth/setup", body);
        api.Clock.Advance(TimeSpan.FromMinutes(31));

        await api.Browser().RefusedAsync(HttpStatusCode.Unauthorized, Failed, "auth/setup", body);
    }

    [Fact]
    public async Task ASetupCodeThatExpiresDuringSetupIsRefused()
    {
        await using var api = new AdminApi(Database.App);
        var code = await api.AddAsync();
        api.Clock.Advance(TimeSpan.FromMinutes(25));
        var browser = api.Browser();
        await browser.ExpectAsync(HttpStatusCode.OK, "auth/setup", new { email = "operator@example.test", setupCode = code });
        var secret = (await browser.GetAsync("auth/enrollment")).GetProperty("secret").GetString()!;
        api.Clock.Advance(TimeSpan.FromMinutes(6));

        await browser.RefusedAsync(HttpStatusCode.BadRequest, "code_invalid", "auth/enrollment",
            new { code = api.Clock.Code(secret), password = AdminApi.Password });
        Assert.Equal(["no-password"], await DatabaseFixture.QueryAsync(Database.App,
            "SELECT 'no-password' FROM identity.users WHERE password_hash IS NULL"));
    }

    [Fact]
    public async Task SetupNeedsAPasswordOfTwelveCharacters()
    {
        await using var api = new AdminApi(Database.App);
        var code = await api.AddAsync();
        var browser = api.Browser();
        await browser.ExpectAsync(HttpStatusCode.OK, "auth/setup", new { email = "operator@example.test", setupCode = code });
        var secret = (await browser.GetAsync("auth/enrollment")).GetProperty("secret").GetString()!;

        await browser.RefusedAsync(HttpStatusCode.BadRequest, "validation_failed", "auth/enrollment",
            new { code = api.Clock.Code(secret), password = "eleven-char" });
        await browser.RefusedAsync(HttpStatusCode.BadRequest, "validation_failed", "auth/enrollment",
            new { code = api.Clock.Code(secret), password = new string('a', 129) });
        await browser.ExpectAsync(
            HttpStatusCode.OK, "auth/enrollment", new { code = api.Clock.Code(secret), password = "twelve chars" });
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task ASignInNeedsThePasswordAndThenACurrentCode(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var user = await api.EnrolledAsync(area: area);
        var browser = await api.PasswordDoneAsync(user);

        Assert.Equal("mfa_required", (await browser.GetAsync("auth/session")).GetProperty("stage").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, await browser.SignedInStatusAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, await browser.StatusAsync("auth/enrollment"));
        foreach (var wrong in (string[])[api.Clock.Code(user.Secret, -2), api.Clock.Code(user.Secret, 2), "not-a-code"])
            await browser.RefusedAsync(HttpStatusCode.BadRequest, "code_invalid", "auth/verify-code", new { code = wrong });

        var signedIn = await browser.ExpectAsync(
            HttpStatusCode.OK, "auth/verify-code", new { code = api.Clock.Code(user.Secret, -1) });

        Assert.Equal("active", signedIn.GetProperty("stage").GetString());
        Assert.Equal(HttpStatusCode.OK, await browser.SignedInStatusAsync());
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task ACodeWorksOnce(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var user = await api.EnrolledAsync(area: area);
        var code = api.Clock.Code(user.Secret);
        await (await api.PasswordDoneAsync(user)).ExpectAsync(HttpStatusCode.OK, "auth/verify-code", new { code });

        var again = await api.PasswordDoneAsync(user);
        await again.RefusedAsync(HttpStatusCode.BadRequest, "code_invalid", "auth/verify-code", new { code });
        // Nor does the older code that is still inside the accepted window.
        await again.RefusedAsync(HttpStatusCode.BadRequest, "code_invalid", "auth/verify-code",
            new { code = api.Clock.Code(user.Secret, -1) });

        Assert.Equal(["reused_code", "reused_code"], await ReasonsAsync(area));
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task EveryStepChangesTheSessionIdentifierAndTheOldOneStops(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var user = await api.EnrolledAsync(area: area);
        var browser = await api.PasswordDoneAsync(user);
        var afterPassword = browser.Token!;

        await browser.ExpectAsync(HttpStatusCode.OK, "auth/verify-code", new { code = api.Clock.Code(user.Secret) });

        Assert.NotEqual(afterPassword, browser.Token);
        Assert.Equal(HttpStatusCode.Unauthorized, await api.StatusWithTokenAsync(afterPassword, area: area));
        Assert.Equal(HttpStatusCode.OK, await api.StatusWithTokenAsync(browser.Token!, area: area));
        Assert.Empty(await DatabaseFixture.QueryAsync(Database.App,
            $"SELECT 'stored' FROM identity.sessions s WHERE strpos(s::text, '{browser.Token}') > 0"));
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task EveryRefusedPasswordLooksTheSameAndRunsOnePasswordCheck(Area area)
    {
        var hasher = new CountingHasher();
        await using var api = new AdminApi(Database.App, configure: builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IPasswordHasher<Account>>(hasher)));
        var user = await api.EnrolledAsync(area: area);
        var other = await api.EnrolledAsync("locked@example.test", area);
        var revoked = await api.EnrolledAsync("revoked@example.test", area);
        await api.ManageAsync(operators => operators.RevokeAsync(AdminApi.Command(revoked.Email), CancellationToken));
        // An account of the other area, and one whose setup never finished.
        var (foreign, foreignReason) = ("consumer@example.test", "not_operator");
        if (area == Area.Admin)
        {
            await api.AddAsync("new@example.test");
            await CreateWithoutRoleAsync(api, foreign);
        }
        else
        {
            Assert.True(await api.StartBrandSetupAsync(api.Browser(area), "new@example.test"));
            (foreign, foreignReason) = ((await api.EnrolledAsync("elsewhere@example.test")).Email, "operator");
        }
        await DatabaseFixture.ExecuteAsync(Database.App,
            $"UPDATE identity.users SET lockout_end = now() + interval '1 day' WHERE email = '{other.Email}'");

        List<string> answers = [];
        foreach (var (email, password) in new[]
                 {
                     ("nobody@example.test", AdminApi.Password), (user.Email, "wrong password here"),
                     (foreign, AdminApi.Password), (other.Email, AdminApi.Password),
                     (revoked.Email, AdminApi.Password), ("new@example.test", AdminApi.Password)
                 })
        {
            var before = hasher.Checks;
            var problem = await api.Browser(area).ExpectAsync(
                HttpStatusCode.Unauthorized, "auth/sign-in", new { email, password });
            Assert.Equal(1, hasher.Checks - before);
            answers.Add(string.Join('|', problem.EnumerateObject().Where(item => item.Name != "traceId")));
        }

        Assert.Single(answers.Distinct());
        Assert.Contains(Failed, answers[0], StringComparison.Ordinal);
        // An unknown email leaves no record.
        Assert.Equal(new[] { "locked", foreignReason, "not_set_up", "revoked", "wrong_password" }.Order(StringComparer.Ordinal),
            (await ReasonsAsync(area)).Order(StringComparer.Ordinal));
        Assert.Empty(await DatabaseFixture.QueryAsync(Database.App, $"""
            SELECT 'email' FROM audit.records r
            WHERE r.action = '{AdminApi.AccountType(area)}.sign_in_failed' AND strpos(r::text, '@') > 0
            """));
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task FiveFailuresLockTheAccountOnEveryInstanceForFifteenMinutes(Area area)
    {
        var clock = new TestClock();
        await using var first = new AdminApi(Database.App, clock);
        await using var second = new AdminApi(Database.App, clock);
        var user = await first.EnrolledAsync(area: area);
        var wrong = new { email = user.Email, password = "wrong password here" };
        var right = new { email = user.Email, password = user.Password };

        foreach (var api in new[] { first, second, first })
            await api.Browser(area).RefusedAsync(HttpStatusCode.Unauthorized, Failed, "auth/sign-in", wrong);
        // A code failure shares the count, and a correct password does not clear it.
        var browser = await second.PasswordDoneAsync(user);
        foreach (var _ in Enumerable.Range(0, 2))
            await browser.RefusedAsync(HttpStatusCode.BadRequest, "code_invalid", "auth/verify-code", new { code = "000000x" });

        await browser.RefusedAsync(HttpStatusCode.BadRequest, "code_invalid", "auth/verify-code",
            new { code = clock.Code(user.Secret) });
        await first.Browser(area).RefusedAsync(HttpStatusCode.Unauthorized, Failed, "auth/sign-in", right);

        clock.Advance(TimeSpan.FromMinutes(15));
        await second.Browser(area).ExpectAsync(HttpStatusCode.OK, "auth/sign-in", right);
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task CompletingSignInClearsTheFailureCount(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var user = await api.EnrolledAsync(area: area);
        foreach (var _ in Enumerable.Range(0, 4))
        {
            await api.Browser(area).ExpectAsync(
                HttpStatusCode.Unauthorized, "auth/sign-in", new { email = user.Email, password = "wrong password here" });
        }

        await api.SignedInAsync(user);

        Assert.Equal(["0"], await DatabaseFixture.QueryAsync(Database.App,
            "SELECT access_failed_count::text FROM identity.users"));
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task ParallelGuessesCannotPassTheLimit(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var user = await api.EnrolledAsync(area: area);
        var browsers = Enumerable.Range(0, 12).Select(_ => api.Browser(area)).ToList();

        await Task.WhenAll(browsers.Select(browser => browser.ExpectAsync(
            HttpStatusCode.Unauthorized, "auth/sign-in", new { email = user.Email, password = "wrong password here" })));

        var reasons = await ReasonsAsync(area);
        Assert.Equal(5, reasons.Count(reason => reason == "wrong_password"));
        Assert.Equal(7, reasons.Count(reason => reason == "locked"));
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task TooManyAttemptsFromOneAddressGet429(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var browser = api.Browser(area);
        var body = new { email = "nobody@example.test", password = AdminApi.Password };
        foreach (var _ in Enumerable.Range(0, 20))
            await browser.ExpectAsync(HttpStatusCode.Unauthorized, "auth/sign-in", body);

        await browser.RefusedAsync(HttpStatusCode.TooManyRequests, "rate_limited", "auth/sign-in", body);
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task TwoSimultaneousUsesOfOneCodeGiveOneSuccess(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var user = await api.EnrolledAsync(area: area);

        // Repeated, because a race may not show on the first attempt.
        foreach (var _ in Enumerable.Range(0, 2))
        {
            var browsers = new[] { await api.PasswordDoneAsync(user), await api.PasswordDoneAsync(user) };
            var code = api.Clock.Code(user.Secret);
            await AssertOneSuccessAsync(area, browsers, "auth/verify-code", new { code });
            api.Clock.Advance(TimeSpan.FromMinutes(1));
        }
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task TwoSimultaneousUsesOfOneRecoveryCodeGiveOneSuccess(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var user = await api.EnrolledAsync(area: area);

        foreach (var code in user.RecoveryCodes.Take(3))
        {
            var browsers = new[] { await api.PasswordDoneAsync(user), await api.PasswordDoneAsync(user) };
            await AssertOneSuccessAsync(area, browsers, "auth/recovery-code", new { code });
        }
    }

    [Fact]
    public async Task TwoSimultaneousCompletionsOfOneSetupCodeGiveOneSuccess()
    {
        await using var api = new AdminApi(Database.App);
        var code = await api.AddAsync();
        var browsers = new[] { api.Browser(), api.Browser() };
        List<object> bodies = [];
        foreach (var browser in browsers)
        {
            await browser.ExpectAsync(HttpStatusCode.OK, "auth/setup", new { email = "operator@example.test", setupCode = code });
            var secret = (await browser.GetAsync("auth/enrollment")).GetProperty("secret").GetString()!;
            bodies.Add(new { code = api.Clock.Code(secret), password = AdminApi.Password });
        }

        var responses = await Task.WhenAll(browsers.Select((browser, index) => browser.PostAsync("auth/enrollment", bodies[index])));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.All(responses, response => Assert.True((int)response.StatusCode < 500));
        Assert.Equal(["10"], await DatabaseFixture.QueryAsync(Database.App, "SELECT count(*)::text FROM identity.recovery_codes"));
    }

    [Theory]
    [InlineData(59, "287082")]
    [InlineData(1111111109, "081804")]
    [InlineData(2000000000, "279037")]
    public void AuthenticatorCodesFollowRfc6238(long unixTime, string expected)
    {
        const string secret = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

        Assert.Equal(unixTime / 30, Totp.Match(secret, expected, DateTimeOffset.FromUnixTimeSeconds(unixTime)));
    }

    private static async Task AssertOneSuccessAsync(Area area, IReadOnlyList<AdminBrowser> browsers, string path, object body)
    {
        // Tokens come first, so that only the requests themselves overlap.
        List<string> tokens = [];
        foreach (var browser in browsers)
            tokens.Add(await browser.CsrfTokenAsync());

        var responses = await Task.WhenAll(browsers.Select(
            (browser, index) => browser.PostAsync(path, body, tokens[index], AdminApi.OriginOf(area))));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.BadRequest], responses.Select(item => item.StatusCode).Order());
    }

    private static async Task CreateWithoutRoleAsync(AdminApi api, string email)
    {
        using var scope = api.Services.CreateScope();
        var accounts = scope.ServiceProvider.GetRequiredService<UserManager<Account>>();
        var account = new Account { UserName = email, Email = email, TwoFactorEnabled = true };
        Assert.True((await accounts.CreateAsync(account, AdminApi.Password)).Succeeded);
    }

    private Task<IReadOnlyList<string>> ReasonsAsync(Area area) => DatabaseFixture.QueryAsync(Database.App,
        $"SELECT reason FROM audit.records WHERE action = '{AdminApi.AccountType(area)}.sign_in_failed' ORDER BY id");

    private Task<IReadOnlyList<string>> ActionsAsync(string like) => DatabaseFixture.QueryAsync(Database.App,
        $"SELECT action FROM audit.records WHERE action LIKE '{like}' AND action NOT IN ('operator.added', 'operator.sign_in_failed') ORDER BY action");

    private sealed class CountingHasher : IPasswordHasher<Account>
    {
        private readonly PasswordHasher<Account> _inner = new();
        private int _checks;

        public int Checks => _checks;

        public string HashPassword(Account user, string password) => _inner.HashPassword(user, password);

        public PasswordVerificationResult VerifyHashedPassword(Account user, string hashedPassword, string providedPassword)
        {
            Interlocked.Increment(ref _checks);
            return _inner.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }
}
