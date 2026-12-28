using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Invitations;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Notification;
using Origin.WebApi.IntegrationTests.Operations;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>US-006 and US-007: an owner manages the staff of their brand, through the API.</summary>
public sealed class TeamTests(DatabaseFixture database) : DatabaseTest(database), IAsyncLifetime
{
    private const string Staff = "staff@example.test";
    private static readonly string[] InventedRights = ["team.manage"];

    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = new AdminApi(Database.App);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        (_brand, _owner) = await BrandWithOwnerAsync("Brand A", "owner@example.test");
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-006-AC01.</summary>
    [Fact]
    public async Task AnInvitedPersonGetsExactlyTheChosenRights()
    {
        var (id, token) = await InviteAsync(_owner, Staff, BrandRights.ReportsRead, BrandRights.ProductsManage);
        var team = await _owner.GetAsync("team");
        var waiting = Assert.Single(team.GetProperty("invitations").EnumerateArray());
        Assert.Equal((id, Staff, "pending", "waiting"),
            (waiting.GetProperty("id").GetGuid(), waiting.Text("email"), waiting.Text("status"), waiting.Text("emailStatus")));

        var staff = await _api.SignedInAsync(await _api.EnrolledAsync(Staff, Area.Brand));
        await staff.ExpectAsync(HttpStatusCode.NoContent, "invitations/accept", new { token });

        await AssertAccessAsync(staff, "staff", BrandRights.ProductsManage, BrandRights.ReportsRead);
        team = await _owner.GetAsync("team");
        Assert.Empty(team.GetProperty("invitations").EnumerateArray());
        Assert.Equal(
            ["owner@example.test owner", $"{Staff} staff"],
            team.GetProperty("members").EnumerateArray().Select(item => $"{item.Text("email")} {item.Text("role")}"));
        Assert.Equal([$"invitation.issued brand_user brand {_brand}"], await QueryAsync($"""
            SELECT concat_ws(' ', action, actor_type, scope_type, scope_id) FROM audit.records
            WHERE action = 'invitation.issued' AND target_id = '{id}'
            """));
    }

    /// <summary>US-006-AC02 and AC07.</summary>
    [Fact]
    public async Task AChangeOfRightsAppliesAtOnceAndAnOlderPageCannotOverwriteIt()
    {
        var staff = await JoinedStaffAsync(Staff, BrandRights.ProductsManage);
        var (member, version) = await MemberAsync(Staff);

        await ChangeRightsAsync(member, version, HttpStatusCode.NoContent, BrandRights.ReportsRead);

        await AssertAccessAsync(staff, "staff", BrandRights.ReportsRead);
        Assert.Equal("member_changed", await ChangeRightsAsync(member, version, HttpStatusCode.Conflict));
        await AssertAccessAsync(staff, "staff", BrandRights.ReportsRead);
        Assert.Equal([$"{BrandRights.ProductsManage} > {BrandRights.ReportsRead}"], await QueryAsync("""
            SELECT concat_ws(' > ', changes->'rights'->>'from', changes->'rights'->>'to') FROM audit.records
            WHERE action = 'membership.rights_changed'
            """));
    }

    /// <summary>US-006-AC03.</summary>
    [Fact]
    public async Task StaffWithEveryRightCannotActAsOwner()
    {
        var staff = await JoinedStaffAsync(Staff, [.. BrandRights.All]);

        Assert.Equal(HttpStatusCode.Forbidden, await staff.StatusAsync("team"));
        await staff.RefusedAsync(HttpStatusCode.Forbidden, "permission_denied", "team/invitations",
            new { email = "friend@example.test", rights = Array.Empty<string>() });

        Assert.Equal(["0 2"], await QueryAsync("""
            SELECT concat_ws(' ', (SELECT count(*) FROM seller.invitations WHERE email = 'friend@example.test'),
                (SELECT count(*) FROM audit.records WHERE action = 'access.denied' AND actor_type = 'brand_user'))
            """));
    }

    /// <summary>US-006-AC04 and TF-07-TC04, for every team endpoint with an ID.</summary>
    [Fact]
    public async Task AnotherBrandsIdsLookUnknownAndNothingThereChanges()
    {
        var (_, ownerB) = await BrandWithOwnerAsync("Brand B", "b@example.test");
        await JoinedStaffAsync("staff-b@example.test", BrandRights.ProductsManage, ownerB);
        var (invitationB, _) = await InviteAsync(ownerB, "waiting-b@example.test");
        var (memberB, version) = await MemberAsync("staff-b@example.test", ownerB);
        var before = await TeamStateAsync();

        foreach (var (member, invitation) in new[] { (memberB, invitationB), (Guid.CreateVersion7(), Guid.CreateVersion7()) })
        {
            Assert.Equal("member_unknown", await ChangeRightsAsync(member, version, HttpStatusCode.NotFound));
            await _owner.RefusedAsync(HttpStatusCode.NotFound, "member_unknown", $"team/members/{member}/revoke");
            foreach (var action in (string[])["resend", "revoke"])
            {
                await _owner.RefusedAsync(
                    HttpStatusCode.NotFound, "invitation_unknown", $"team/invitations/{invitation}/{action}");
            }
        }

        Assert.Equal(before, await TeamStateAsync());
        Assert.DoesNotContain("-b@example.test", (await _owner.GetAsync("team")).GetRawText(), StringComparison.Ordinal);
    }

    /// <summary>US-006-AC05.</summary>
    [Fact]
    public async Task RightsCannotBeInventedAndTheBrandCannotBeChosen()
    {
        var (other, _) = await BrandWithOwnerAsync("Brand B", "b@example.test");

        await _owner.RefusedAsync(HttpStatusCode.BadRequest, "validation_failed", "team/invitations",
            new { email = Staff, rights = InventedRights });
        await _owner.ExpectAsync(HttpStatusCode.Created, "team/invitations",
            new { email = Staff, rights = Array.Empty<string>(), brandId = other, role = "owner" });

        Assert.Equal([$"{_brand} staff"], await QueryAsync(
            $"SELECT concat_ws(' ', brand_id, role) FROM seller.invitations WHERE email = '{Staff}'"));
    }

    /// <summary>US-006-AC06.</summary>
    [Fact]
    public async Task TenInvitationEmailsADayAreSentAtMost()
    {
        var (id, _) = await InviteAsync(_owner, Staff);
        for (var sent = 1; sent < 10; sent++)
            await _owner.ExpectAsync(HttpStatusCode.NoContent, $"team/invitations/{id}/resend");

        await _owner.RefusedAsync(HttpStatusCode.TooManyRequests, "invitation_limit", $"team/invitations/{id}/resend");
        await _owner.RefusedAsync(HttpStatusCode.TooManyRequests, "invitation_limit", "team/invitations",
            new { email = "next@example.test", rights = Array.Empty<string>() });

        await ExecuteAsync("UPDATE seller.invitation_sends SET sent_at = sent_at - interval '25 hours'");
        await InviteAsync(_owner, "next@example.test");
    }

    /// <summary>US-006-AC06.</summary>
    [Fact]
    public async Task ABrandHasAtMostTwentyStaffCountingWaitingInvitations()
    {
        await ExecuteAsync($"""
            INSERT INTO seller.memberships (id, brand_id, account_id, role, started_at, version)
            SELECT gen_random_uuid(), '{_brand}', gen_random_uuid(), 'staff', now(), 1 FROM generate_series(1, 19)
            """);
        var (id, _) = await InviteAsync(_owner, Staff);

        await _owner.RefusedAsync(HttpStatusCode.Conflict, "team_limit", "team/invitations",
            new { email = "next@example.test", rights = Array.Empty<string>() });

        await _owner.ExpectAsync(HttpStatusCode.NoContent, $"team/invitations/{id}/revoke");
        await InviteAsync(_owner, "next@example.test");
    }

    /// <summary>US-007-AC01 and AC06.</summary>
    [Fact]
    public async Task ARemovedPersonLosesAccessAtOnceAndReturnsOnlyWithTheNewRights()
    {
        var staff = await JoinedStaffAsync(Staff, BrandRights.EvidenceAccess);
        var (member, _) = await MemberAsync(Staff);
        var (_, oldToken) = await InviteAsync(_owner, Staff, BrandRights.EvidenceAccess);

        await _owner.ExpectAsync(HttpStatusCode.NoContent, $"team/members/{member}/revoke");

        await AssertNoBrandAsync(staff);
        await staff.RefusedAsync(HttpStatusCode.BadRequest, "invitation_invalid", "invitations/accept",
            new { token = oldToken });
        Assert.Equal([$"brand_user brand {_brand} {member}"], await QueryAsync("""
            SELECT concat_ws(' ', actor_type, scope_type, scope_id, target_id) FROM audit.records
            WHERE action = 'membership.ended'
            """));

        var (_, token) = await InviteAsync(_owner, Staff, BrandRights.ReportsRead);
        await staff.ExpectAsync(HttpStatusCode.NoContent, "invitations/accept", new { token });
        await AssertAccessAsync(staff, "staff", BrandRights.ReportsRead);
    }

    /// <summary>US-007-AC02.</summary>
    [Fact]
    public async Task APauseStopsInvitingButNotRemovalOrWithdrawal()
    {
        var staff = await JoinedStaffAsync(Staff);
        var (member, _) = await MemberAsync(Staff);
        var (id, _) = await InviteAsync(_owner, "waiting@example.test");
        await _operator.PauseAsync("brand_onboarding", _brand);

        await _owner.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", "team/invitations",
            new { email = "next@example.test", rights = Array.Empty<string>() });
        await _owner.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", $"team/invitations/{id}/resend");

        await _owner.ExpectAsync(HttpStatusCode.NoContent, $"team/invitations/{id}/revoke");
        await _owner.ExpectAsync(HttpStatusCode.NoContent, $"team/members/{member}/revoke");
        await AssertNoBrandAsync(staff);
    }

    /// <summary>US-007-AC07.</summary>
    [Fact]
    public async Task TheOwnerCannotBeRemovedOrGivenOtherRights()
    {
        var (owner, version) = await MemberAsync("owner@example.test");

        await _owner.RefusedAsync(HttpStatusCode.Forbidden, "permission_denied", $"team/members/{owner}/revoke");
        Assert.Equal("permission_denied", await ChangeRightsAsync(owner, version, HttpStatusCode.Forbidden));

        await AssertAccessAsync(_owner, "owner", [.. BrandRights.All]);
    }

    private async Task<(Guid Brand, AdminBrowser Owner)> BrandWithOwnerAsync(string name, string email)
    {
        var brand = await _operator.RegisterBrandAsync(name);
        await _operator.ApproveAsync("brand_onboarding", brandId: brand);
        var user = await _api.EnrolledAsync(email, Area.Brand);
        await ExecuteAsync($"""
            INSERT INTO seller.memberships (id, brand_id, account_id, role, started_at, version)
            SELECT gen_random_uuid(), '{brand}', id, 'owner', now(), 1 FROM identity.users WHERE email = '{email}'
            """);
        return (brand, await _api.SignedInAsync(user));
    }

    /// <summary>Invites and gives the token of the link that the worker would send.</summary>
    private async Task<(Guid Id, string Token)> InviteAsync(AdminBrowser owner, string email, params string[] rights)
    {
        var id = (await owner.ExpectAsync(HttpStatusCode.Created, "team/invitations", new { email, rights }))
            .GetProperty("id").GetGuid();
        using var scope = _api.Services.CreateScope();
        var found = await scope.ServiceProvider.GetRequiredService<IInvitationMail>().FindAsync(id, 1, CancellationToken);
        return (id, found.Mail!.Link.Split('#')[1]);
    }

    private Task<AdminBrowser> JoinedStaffAsync(string email, params string[] rights) =>
        JoinedStaffAsync(email, rights, _owner);

    private Task<AdminBrowser> JoinedStaffAsync(string email, string right, AdminBrowser owner) =>
        JoinedStaffAsync(email, [right], owner);

    private async Task<AdminBrowser> JoinedStaffAsync(string email, string[] rights, AdminBrowser owner)
    {
        var (_, token) = await InviteAsync(owner, email, rights);
        var staff = await _api.SignedInAsync(await _api.EnrolledAsync(email, Area.Brand));
        await staff.ExpectAsync(HttpStatusCode.NoContent, "invitations/accept", new { token });
        return staff;
    }

    private async Task<(Guid Id, int Version)> MemberAsync(string email, AdminBrowser? owner = null)
    {
        var member = (await (owner ?? _owner).GetAsync("team")).GetProperty("members").EnumerateArray()
            .Single(item => item.Text("email") == email);
        return (member.GetProperty("id").GetGuid(), member.GetProperty("version").GetInt32());
    }

    /// <summary>The error code, or null when the change was accepted.</summary>
    private async Task<string?> ChangeRightsAsync(
        Guid member, int version, HttpStatusCode expected, params string[] rights)
    {
        using var response = await _owner.PutAsync($"team/members/{member}/rights", new { rights, version });
        var text = await response.Content.ReadAsStringAsync(CancellationToken);
        Assert.True(response.StatusCode == expected, $"{(int)response.StatusCode} {text}");
        return text.Length == 0 ? null : JsonElement.Parse(text).Text("code");
    }

    private Task<IReadOnlyList<string>> TeamStateAsync() => QueryAsync("""
        SELECT concat_ws(' ', 'member', id, version, ended_at) FROM seller.memberships
        UNION ALL SELECT concat_ws(' ', 'invitation', id, status, issue_number) FROM seller.invitations
        UNION ALL SELECT concat_ws(' ', 'right', membership_id, "right") FROM seller.membership_rights
        ORDER BY 1
        """);

    private static async Task AssertAccessAsync(AdminBrowser browser, string role, params string[] rights)
    {
        var access = await browser.GetAsync("access");
        Assert.Equal(role, access.Text("role"));
        Assert.Equal(rights, access.GetProperty("rights").EnumerateArray().Select(item => item.GetString()!));
    }

    private static async Task AssertNoBrandAsync(AdminBrowser browser) =>
        Assert.Null((await browser.GetAsync("access")).Text("role"));

    private Task ExecuteAsync(string sql) => DatabaseFixture.ExecuteAsync(Database.App, sql);

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
