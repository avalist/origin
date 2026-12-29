using Origin.BuildingBlocks.Results;
using Origin.Modules.Seller.Domain;

namespace Origin.Modules.UnitTests.Seller;

/// <summary>US-006 and US-008: who can be invited to, changed in or removed from a brand. TeamTests checks what is loaded and saved.</summary>
public sealed class BrandTeamTests
{
    private const string Email = "next@example.test";
    private static readonly DateTimeOffset Now = new(2030, 6, 15, 5, 0, 0, TimeSpan.Zero);
    private static readonly Guid Brand = Guid.NewGuid();
    private static readonly Guid Inviter = Guid.NewGuid();

    [Fact]
    public void ABrandHasAtMostTwentyStaffCountingWaitingInvitations()
    {
        var waiting = StaffInvitation("waiting@example.test");
        var others = new[] { Member(BrandRoles.Owner) };

        Assert.Null(Problem(InviteStaff(Team([.. others, .. Staff(18)], waiting))));
        Assert.Equal("team_limit", Problem(InviteStaff(Team([.. others, .. Staff(19)], waiting))));
    }

    [Fact]
    public void AnOwnerInvitationTakesNoStaffPlace() =>
        Assert.Null(Problem(InviteStaff(Team(Staff(19), OwnerInvitation("owner@example.test")))));

    [Fact]
    public void TenStaffInvitationEmailsADayAreSentAtMost()
    {
        var waiting = StaffInvitation("waiting@example.test");
        var team = Team([], waiting);

        Assert.Null(Problem(InviteStaff(team, recentEmails: 9)));
        Assert.Equal("invitation_limit", Problem(InviteStaff(team, recentEmails: 10)));
        Assert.Null(Problem(team.StaffInvitationToResend(waiting.Id, 9)));
        Assert.Equal("invitation_limit", Problem(team.StaffInvitationToResend(waiting.Id, 10)));
    }

    [Fact]
    public void AnAddressWaitsForOneInvitationWhateverItsCase()
    {
        var team = Team([], StaffInvitation("NEXT@example.test"));

        Assert.Equal("invitation_pending", Problem(InviteStaff(team)));
        Assert.Equal("invitation_pending", Problem(team.InviteOwner($" {Email} ", null, Inviter, Now)));
    }

    [Fact]
    public void ABrandWaitsForOneNewOwner() =>
        Assert.Equal("invitation_pending", Problem(
            Team([], OwnerInvitation("first@example.test")).InviteOwner(Email, null, Inviter, Now)));

    [Fact]
    public void OnlyReplacingAnOwnerNeedsAndKeepsAReason()
    {
        const string reason = "Synthetic ownership change";
        var owned = Team([Member(BrandRoles.Owner)]);

        Assert.Equal("reason_required", Problem(owned.InviteOwner(Email, null, Inviter, Now)));
        Assert.Equal(reason, Value(owned.InviteOwner(Email, $" {reason} ", Inviter, Now)).Reason);
        Assert.Null(Value(Team([]).InviteOwner(Email, reason, Inviter, Now)).Reason);
    }

    [Fact]
    public void AnOwnerInvitationIsUnknownAmongStaffInvitations()
    {
        var invitation = OwnerInvitation("owner@example.test");

        Assert.Equal("invitation_unknown", Problem(Team([], invitation).StaffInvitationToResend(invitation.Id, 0)));
    }

    [Fact]
    public void TheOwnerCannotBeRemovedOrGivenOtherRights()
    {
        var owner = Member(BrandRoles.Owner);
        var team = Team([owner, .. Staff(1)]);

        Assert.Equal("permission_denied", Problem(team.ChangeableStaff(owner.Id)));
        Assert.Equal("permission_denied", Problem(team.ChangeableStaff(owner.Id, owner.Version)));
    }

    [Fact]
    public void AChangeBasedOnAnOlderVersionIsRefusedButRemovalIsNot()
    {
        var staff = Member(BrandRoles.Staff);
        var team = Team([staff]);
        var seen = staff.Version;
        Assert.Null(Problem(team.ChangeableStaff(staff.Id, seen)));

        staff.RightsChanged();

        Assert.Equal("member_changed", Problem(team.ChangeableStaff(staff.Id, seen)));
        Assert.Null(Problem(team.ChangeableStaff(staff.Id)));
        Assert.Equal("member_unknown", Problem(team.ChangeableStaff(Guid.NewGuid())));
    }

    [Fact]
    public void ANewOwnerReplacesTheOldOneAndTheirOwnStaffPlace()
    {
        var owner = Member(BrandRoles.Owner);
        var promoted = Member(BrandRoles.Staff);
        var other = Member(BrandRoles.Staff);

        var ended = Team([owner, promoted, other])
            .EndReplacedBy(OwnerInvitation(Email), promoted.AccountId, Now);

        Assert.Equal([owner, promoted], ended);
        Assert.All(ended, member => Assert.Equal((Now, Inviter), (member.EndedAt, member.EndedBy)));
        Assert.Null(other.EndedAt);
    }

    [Fact]
    public void NewStaffReplaceNobody()
    {
        var owner = Member(BrandRoles.Owner);

        Assert.Empty(Team([owner]).EndReplacedBy(StaffInvitation(Email), Guid.NewGuid(), Now));
        Assert.Null(owner.EndedAt);
    }

    private static BrandTeam Team(Membership[] active, params Invitation[] pending) => new(Brand, active, pending);

    private static Result<Invitation> InviteStaff(BrandTeam team, int recentEmails = 0) =>
        team.InviteStaff(Email, [], recentEmails, Inviter, Now);

    private static Membership[] Staff(int count) =>
        [.. Enumerable.Range(0, count).Select(_ => Member(BrandRoles.Staff))];

    private static Membership Member(string role) => new()
    {
        Id = Guid.NewGuid(),
        BrandId = Brand,
        AccountId = Guid.NewGuid(),
        Role = role,
        StartedAt = Now
    };

    private static Invitation StaffInvitation(string email) => Invitation.ForStaff(Brand, email, [], Inviter, Now);

    private static Invitation OwnerInvitation(string email) => Invitation.ForOwner(Brand, email, null, Inviter, Now);

    private static string? Problem<T>(Result<T> result) => result.Errors.SingleOrDefault()?.Code;

    private static Invitation Value(Result<Invitation> result)
    {
        Assert.True(result.TryGetValue(out var invitation));
        return invitation;
    }
}
