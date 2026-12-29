using Origin.Modules.Seller.Domain;

namespace Origin.Modules.UnitTests.Seller;

public sealed class InvitationTests
{
    private static readonly DateTimeOffset Now = new(2030, 6, 15, 5, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ALinkLastsSevenDaysAndAResendRestartsThem()
    {
        var invitation = Issued();
        var end = Now.AddDays(7);

        Assert.False(invitation.IsExpired(end.AddSeconds(-1)));
        Assert.True(invitation.IsExpired(end));

        invitation.Issue([2], "second", end);

        Assert.False(invitation.IsExpired(end));
        Assert.Equal(2, invitation.IssueNumber);
    }

    [Fact]
    public void AnEndedInvitationCannotBeUsedAgain()
    {
        var accepted = Issued();
        accepted.Accept(Now);
        var revoked = Issued();
        revoked.Revoke(Now);

        Assert.Throws<InvalidOperationException>(() => accepted.Revoke(Now));
        Assert.Throws<InvalidOperationException>(() => revoked.Accept(Now));
        Assert.Throws<InvalidOperationException>(() => revoked.Issue([2], "second", Now));
        Assert.Equal((InvitationStatus.Accepted, InvitationStatus.Revoked), (accepted.Status, revoked.Status));
    }

    private static Invitation Issued()
    {
        var invitation = Invitation.ForStaff(Guid.NewGuid(), "staff@example.test", [], Guid.NewGuid(), Now);
        invitation.Issue([1], "first", Now);
        return invitation;
    }
}
