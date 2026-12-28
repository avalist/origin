using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Origin.BuildingBlocks.Invitations;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Notification;
using Origin.WebApi.IntegrationTests.Operations;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>US-005 and US-008-AC05 and AC07: from an invitation link to membership, through the API.</summary>
public sealed class InvitationAcceptanceTests(DatabaseFixture database) : DatabaseTest(database), IAsyncLifetime
{
    private const string Email = "owner@example.test";

    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private Guid _brand;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = new AdminApi(Database.App);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        _brand = await RegisterAsync("Synthetic roaster");
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    [Fact]
    public async Task SetupCannotRestartWhenEnrollmentFinishesWhileTheRequestWaits()
    {
        var (_, token) = await InviteAsync();
        await _api.Browser(Area.Brand).ExpectAsync(HttpStatusCode.NoContent, "invitations/start-setup", new { token });

        await using var connection = new NpgsqlConnection(Database.App);
        await connection.OpenAsync(CancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(CancellationToken);
        await using var command = new NpgsqlCommand(
            "UPDATE identity.users SET email_confirmed = true, two_factor_enabled = true, password_hash = 'set' WHERE email = @email",
            connection, transaction);
        command.Parameters.AddWithValue("email", Email);
        Assert.Equal(1, await command.ExecuteNonQueryAsync(CancellationToken));

        var request = _api.Browser(Area.Brand).RefusedAsync(
            HttpStatusCode.Conflict, "account_unavailable", "invitations/start-setup", new { token });
        var started = System.Diagnostics.Stopwatch.StartNew();
        while ((await QueryAsync(
            $"SELECT 'waiting' FROM pg_stat_activity WHERE {connection.ProcessID} = ANY(pg_blocking_pids(pid))")).Count == 0)
        {
            Assert.False(request.IsCompleted, "Setup did not wait for enrollment.");
            Assert.True(started.Elapsed < TimeSpan.FromSeconds(10), "Setup did not reach the account lock.");
            await Task.Delay(20, CancellationToken);
        }

        await transaction.CommitAsync(CancellationToken);
        await request;
    }

    [Fact]
    public async Task ANewOwnerSetsUpFromTheLinkAndJoinsThatBrandOnly()
    {
        var (id, token) = await InviteAsync();
        var browser = _api.Browser(Area.Brand);

        var opened = await OpenAsync(browser, token);
        Assert.Equal(
            ("Synthetic roaster", "owner", Email, "set_up"),
            (opened.Text("brandName"), opened.Text("role"), opened.Text("email"), opened.Text("nextStep")));
        await browser.ExpectAsync(HttpStatusCode.NoContent, "invitations/start-setup", new { token });
        var secret = (await browser.GetAsync("auth/enrollment")).GetProperty("secret").GetString()!;
        var enrolled = await browser.ExpectAsync(
            HttpStatusCode.OK, "auth/enrollment", new { code = _api.Clock.Code(secret), password = AdminApi.Password });
        Assert.NotEmpty(enrolled.GetProperty("recoveryCodes").EnumerateArray());
        await AcceptAsync(browser, token);

        var access = await browser.GetAsync("access");
        Assert.Equal((_brand, "owner"), (access.GetProperty("brand").GetProperty("id").GetGuid(), access.Text("role")));
        var brand = await _operator.GetAsync($"brands/{_brand}");
        Assert.Equal(("active", Email), (brand.Text("ownerState"), brand.Text("ownerEmail")));
        Assert.Equal("accepted", Assert.Single(brand.GetProperty("ownerInvitations").EnumerateArray()).Text("status"));
        Assert.Equal(["accepted"], await QueryAsync(
            $"SELECT status FROM seller.invitations WHERE id = '{id}' AND encrypted_token IS NULL AND ended_at IS NOT NULL"));
        Assert.Equal(
            [$"invitation.accepted brand_user brand {_brand}", $"membership.started brand_user brand {_brand}"],
            await QueryAsync("""
                SELECT concat_ws(' ', action, actor_type, scope_type, scope_id) FROM audit.records
                WHERE action IN ('invitation.accepted', 'membership.started') ORDER BY action
                """));
    }

    /// <summary>US-005-AC02 and AC05.</summary>
    [Fact]
    public async Task OnlyTheInvitedAccountAcceptsAndAnExistingOneIsNotCreatedAgain()
    {
        var invited = await _api.EnrolledAsync(Email, Area.Brand);
        var other = await _api.SignedInAsync(await _api.EnrolledAsync("other@example.test", Area.Brand));
        var (_, token) = await InviteAsync();

        await other.RefusedAsync(HttpStatusCode.Forbidden, "invitation_not_for_account", "invitations/accept", new { token });

        Assert.Equal("sign_in", (await OpenAsync(_api.Browser(Area.Brand), token)).Text("nextStep"));
        var browser = await _api.SignedInAsync(invited);
        await AcceptAsync(browser, token);
        Assert.Equal("owner", (await browser.GetAsync("access")).Text("role"));
        Assert.Equal(["3"], await QueryAsync("SELECT count(*)::text FROM identity.users"));
    }

    /// <summary>US-005-AC03 and US-008-AC05.</summary>
    [Fact]
    public async Task ALinkThatWasReplacedWithdrawnOrExpiredOpensNothing()
    {
        var (id, replaced) = await InviteAsync();
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"brands/{_brand}/owner-invitations/{id}/resend");
        var current = await TokenAsync(id, issue: 2);
        var visitor = _api.Browser(Area.Brand);

        await AssertInvalidAsync(visitor, replaced);
        await AssertInvalidAsync(visitor, "made-up-token");
        await ExecuteAsync("UPDATE seller.invitations SET expires_at = now() - interval '1 minute'");
        await AssertInvalidAsync(visitor, current);
        await ExecuteAsync("UPDATE seller.invitations SET expires_at = now() + interval '1 day'");
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"brands/{_brand}/owner-invitations/{id}/revoke");
        await AssertInvalidAsync(visitor, current);

        Assert.Equal(["1 0"], await QueryAsync("""
            SELECT concat_ws(' ', (SELECT count(*) FROM identity.users), (SELECT count(*) FROM seller.memberships))
            """));
    }

    [Fact]
    public async Task TwoAcceptancesAtOnceMakeOneMembership()
    {
        var user = await _api.EnrolledAsync(Email, Area.Brand);
        AdminBrowser[] browsers = [await _api.SignedInAsync(user), await _api.SignedInAsync(user)];
        var (_, token) = await InviteAsync();

        var responses = await Task.WhenAll(browsers.Select(browser => browser.PostAsync("invitations/accept", new { token })));

        Assert.Equal(
            [HttpStatusCode.NoContent, HttpStatusCode.BadRequest],
            responses.Select(response => response.StatusCode).Order());
        Assert.Equal(["1"], await QueryAsync("SELECT count(*)::text FROM seller.memberships"));
        // The used link stays used.
        await AssertInvalidAsync(browsers[0], token);
    }

    /// <summary>US-005-AC06.</summary>
    [Fact]
    public async Task ASessionWithoutAConfirmedAuthenticatorCannotAccept()
    {
        var (_, token) = await InviteAsync();
        var setup = _api.Browser(Area.Brand);
        await setup.ExpectAsync(HttpStatusCode.NoContent, "invitations/start-setup", new { token });

        await setup.RefusedAsync(HttpStatusCode.Unauthorized, "authentication_required", "invitations/accept", new { token });

        Assert.Equal(["0"], await QueryAsync("SELECT count(*)::text FROM seller.memberships"));
    }

    /// <summary>US-005-AC07.</summary>
    [Fact]
    public async Task AnOperatorOrAMemberOfAnotherBrandCannotJoin()
    {
        var user = await _api.EnrolledAsync(Email, Area.Brand);
        var browser = await _api.SignedInAsync(user);
        var (_, first) = await InviteAsync();
        await AcceptAsync(browser, first);
        var second = await RegisterAsync("Second brand");

        var (_, member) = await InviteAsync(brand: second);
        await browser.RefusedAsync(HttpStatusCode.Conflict, "account_unavailable", "invitations/open", new { token = member });
        await browser.RefusedAsync(HttpStatusCode.Conflict, "account_unavailable", "invitations/accept", new { token = member });

        var third = await RegisterAsync("Third brand");
        var (_, operatorLink) = await InviteAsync("operator@example.test", third);
        await _api.Browser(Area.Brand).RefusedAsync(
            HttpStatusCode.Conflict, "account_unavailable", "invitations/start-setup", new { token = operatorLink });
        Assert.Equal(["1 2"], await QueryAsync("""
            SELECT concat_ws(' ', (SELECT count(*) FROM seller.memberships),
                (SELECT count(*) FROM seller.invitations WHERE status = 'pending'))
            """));
    }

    [Fact]
    public async Task AResetAccountNeedsItsSetupCodeAndNotOnlyTheLink()
    {
        await _api.EnrolledAsync(Email, Area.Brand);
        var reset = await _api.ManageAsync(accounts => accounts.ResetAsync(AdminApi.Command(Email), CancellationToken));
        Assert.True(reset.IsSuccess);
        var (_, token) = await InviteAsync();
        var browser = _api.Browser(Area.Brand);

        Assert.Equal("setup_code", (await OpenAsync(browser, token)).Text("nextStep"));
        await browser.RefusedAsync(HttpStatusCode.Conflict, "account_unavailable", "invitations/start-setup", new { token });
    }

    [Fact]
    public async Task APauseStopsOpeningAndAccepting()
    {
        var browser = await _api.SignedInAsync(await _api.EnrolledAsync(Email, Area.Brand));
        var (_, token) = await InviteAsync();
        await _operator.PauseAsync("brand_onboarding", _brand);

        foreach (var path in (string[])["invitations/open", "invitations/accept"])
            await browser.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", path, new { token });
    }

    /// <summary>US-008-AC07. The new owner was staff of the brand, which the team endpoints will make possible.</summary>
    [Fact]
    public async Task ANewOwnerReplacesTheOldOneAtOnce()
    {
        var oldOwner = await _api.SignedInAsync(await _api.EnrolledAsync(Email, Area.Brand));
        var (_, first) = await InviteAsync();
        await AcceptAsync(oldOwner, first);
        var next = await _api.EnrolledAsync("next@example.test", Area.Brand);
        await ExecuteAsync($"""
            INSERT INTO seller.memberships (id, brand_id, account_id, role, started_at, version)
            SELECT gen_random_uuid(), '{_brand}', id, 'staff', now(), 1 FROM identity.users WHERE email = 'next@example.test'
            """);
        var (_, token) = await InviteAsync("next@example.test", reason: "Synthetic ownership change");
        Assert.Equal("owner", (await oldOwner.GetAsync("access")).Text("role"));

        var newOwner = await _api.SignedInAsync(next);
        await AcceptAsync(newOwner, token);

        Assert.Equal("owner", (await newOwner.GetAsync("access")).Text("role"));
        Assert.Null((await oldOwner.GetAsync("access")).Text("role"));
        Assert.Equal("next@example.test", (await _operator.GetAsync($"brands/{_brand}")).Text("ownerEmail"));
        Assert.Equal(["1 2 2"], await QueryAsync("""
            SELECT concat_ws(' ', count(*) FILTER (WHERE ended_at IS NULL), count(*) FILTER (WHERE ended_at IS NOT NULL),
                (SELECT count(*) FROM audit.records
                 WHERE action = 'membership.ended' AND reason = 'Synthetic ownership change'))
            FROM seller.memberships
            """));
    }

    private async Task<Guid> RegisterAsync(string name)
    {
        var brand = await _operator.RegisterBrandAsync(name);
        await _operator.ApproveAsync("brand_onboarding", brandId: brand);
        return brand;
    }

    private async Task<(Guid Id, string Token)> InviteAsync(string email = Email, Guid? brand = null, string? reason = null)
    {
        var id = (await _operator.ExpectAsync(
            HttpStatusCode.Created, $"brands/{brand ?? _brand}/owner-invitations", new { email, reason }))
            .GetProperty("id").GetGuid();
        return (id, await TokenAsync(id));
    }

    /// <summary>The token of the link that the worker would send.</summary>
    private async Task<string> TokenAsync(Guid invitationId, int issue = 1)
    {
        using var scope = _api.Services.CreateScope();
        var found = await scope.ServiceProvider.GetRequiredService<IInvitationMail>()
            .FindAsync(invitationId, issue, CancellationToken);
        return found.Mail!.Link.Split('#')[1];
    }

    private static Task<JsonElement> OpenAsync(AdminBrowser browser, string token) =>
        browser.ExpectAsync(HttpStatusCode.OK, "invitations/open", new { token });

    private static async Task AcceptAsync(AdminBrowser browser, string token) =>
        await browser.ExpectAsync(HttpStatusCode.NoContent, "invitations/accept", new { token });

    private static Task AssertInvalidAsync(AdminBrowser browser, string token) =>
        browser.RefusedAsync(HttpStatusCode.BadRequest, "invitation_invalid", "invitations/open", new { token });

    private Task ExecuteAsync(string sql) => DatabaseFixture.ExecuteAsync(Database.App, sql);

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
