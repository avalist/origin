using System.Net;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Identity;

public sealed class RecoveryAndSessionTests(DatabaseFixture database) : DatabaseTest(database)
{
    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task ARecoveryCodeOnlyAllowsEnrollingANewAuthenticator(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var user = await api.EnrolledAsync(area: area);
        var other = await api.SignedInAsync(user);
        var browser = await api.PasswordDoneAsync(user);

        // Case, spaces and hyphens are how people retype it.
        var typed = user.RecoveryCodes[0].ToUpperInvariant().Insert(5, "-");
        var result = await browser.ExpectAsync(HttpStatusCode.OK, "auth/recovery-code", new { code = typed });

        Assert.Equal("enrolling", result.GetProperty("stage").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, await browser.SignedInStatusAsync());
        var enrollment = await browser.GetAsync("auth/enrollment");
        Assert.False(enrollment.GetProperty("needsPassword").GetBoolean());
        var secret = enrollment.GetProperty("secret").GetString()!;
        Assert.NotEqual(user.Secret, secret);

        var completed = await browser.ExpectAsync(HttpStatusCode.OK, "auth/enrollment", new { code = api.Clock.Code(secret) });
        api.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(HttpStatusCode.OK, await browser.SignedInStatusAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, await other.SignedInStatusAsync());
        var again = await api.PasswordDoneAsync(user);
        await again.RefusedAsync(HttpStatusCode.BadRequest, "code_invalid", "auth/verify-code", new { code = api.Clock.Code(user.Secret) });
        await again.RefusedAsync(HttpStatusCode.BadRequest, "code_invalid", "auth/recovery-code", new { code = user.RecoveryCodes[1] });
        var replacement = completed.GetProperty("recoveryCodes")[0].GetString();
        await again.ExpectAsync(HttpStatusCode.OK, "auth/recovery-code", new { code = replacement });
        var type = AdminApi.AccountType(area);
        Assert.Equal([$"{type}.authenticator_enrolled", $"{type}.recovery_code_used"], await DatabaseFixture.QueryAsync(
            Database.App, $"""
                SELECT DISTINCT action FROM audit.records
                WHERE action IN ('{type}.authenticator_enrolled', '{type}.recovery_code_used') ORDER BY action
                """));
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task AnAbandonedRecoveryLeavesTheCodeUsedAndTheOldAuthenticatorWorking(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var user = await api.EnrolledAsync(area: area);
        var browser = await api.PasswordDoneAsync(user);
        await browser.ExpectAsync(HttpStatusCode.OK, "auth/recovery-code", new { code = user.RecoveryCodes[0] });
        await browser.GetAsync("auth/enrollment");
        await browser.ExpectAsync(HttpStatusCode.NoContent, "auth/sign-out");

        var again = await api.PasswordDoneAsync(user);
        await again.RefusedAsync(HttpStatusCode.BadRequest, "code_invalid", "auth/recovery-code", new { code = user.RecoveryCodes[0] });

        await api.SignedInAsync(user);
    }

    [Theory]
    [InlineData("reset", Area.Admin)]
    [InlineData("revoke", Area.Admin)]
    [InlineData("reset", Area.Brand)]
    [InlineData("revoke", Area.Brand)]
    public async Task ResetAndRevokeApplyToTheNextRequest(string command, Area area)
    {
        await using var api = new AdminApi(Database.App);
        var user = await api.EnrolledAsync(area: area);
        var browser = await api.SignedInAsync(user);
        Assert.Equal(HttpStatusCode.OK, await browser.SignedInStatusAsync());

        if (command == "reset")
            await api.ManageAsync(operators => operators.ResetAsync(AdminApi.Command(user.Email), CancellationToken));
        else
            await api.ManageAsync(operators => operators.RevokeAsync(AdminApi.Command(user.Email), CancellationToken));

        Assert.Equal(HttpStatusCode.Unauthorized, await browser.SignedInStatusAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, await browser.StatusAsync("auth/session"));
        await api.Browser(area).RefusedAsync(HttpStatusCode.Unauthorized, "sign_in_failed", "auth/sign-in",
            new { email = user.Email, password = user.Password });
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task ASessionEndsAfterThirtyIdleMinutes(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var browser = await api.SignedInAsync(await api.EnrolledAsync(area: area));

        api.Clock.Advance(TimeSpan.FromMinutes(20));
        Assert.Equal(HttpStatusCode.OK, await browser.SignedInStatusAsync());
        api.Clock.Advance(TimeSpan.FromMinutes(20));
        // Reading the session does not count as activity.
        Assert.Equal(HttpStatusCode.OK, await browser.StatusAsync("auth/session"));
        api.Clock.Advance(TimeSpan.FromMinutes(11));

        Assert.Equal(HttpStatusCode.Unauthorized, await browser.StatusAsync("auth/session"));
        Assert.Equal(HttpStatusCode.Unauthorized, await browser.SignedInStatusAsync());
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task ASessionEndsAfterEightHoursEvenWhenUsed(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var browser = await api.SignedInAsync(await api.EnrolledAsync(area: area));

        // Sign-in left the clock one minute on, so this stops just short of eight hours.
        foreach (var _ in Enumerable.Range(0, 19))
        {
            api.Clock.Advance(TimeSpan.FromMinutes(25));
            Assert.Equal(HttpStatusCode.OK, await browser.SignedInStatusAsync());
        }

        api.Clock.Advance(TimeSpan.FromMinutes(5));

        Assert.Equal(HttpStatusCode.Unauthorized, await browser.SignedInStatusAsync());
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task AnUnfinishedSignInExpiresAfterTenMinutes(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var user = await api.EnrolledAsync(area: area);
        var browser = await api.PasswordDoneAsync(user);
        api.Clock.Advance(TimeSpan.FromMinutes(10));

        await browser.RefusedAsync(HttpStatusCode.Unauthorized, "authentication_required", "auth/verify-code",
            new { code = api.Clock.Code(user.Secret) });
    }

    [Theory]
    [InlineData(Area.Admin)]
    [InlineData(Area.Brand)]
    public async Task SigningOutEndsTheSessionAndIsAudited(Area area)
    {
        await using var api = new AdminApi(Database.App);
        var browser = await api.SignedInAsync(await api.EnrolledAsync(area: area));
        var token = browser.Token!;

        await browser.ExpectAsync(HttpStatusCode.NoContent, "auth/sign-out");

        Assert.Equal(HttpStatusCode.Unauthorized, await api.StatusWithTokenAsync(token, area: area));
        Assert.Contains(browser.LastSetCookies, cookie => cookie.StartsWith(AdminApi.SessionCookieOf(area) + "=;", StringComparison.Ordinal));
        Assert.Single(await DatabaseFixture.QueryAsync(Database.App,
            $"SELECT action FROM audit.records WHERE action = '{AdminApi.AccountType(area)}.signed_out'"));
    }
}
