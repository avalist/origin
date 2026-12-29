using Origin.Modules.Identity.Domain;

namespace Origin.Modules.UnitTests.Identity;

/// <summary>How long a session lasts. RecoveryAndSessionTests checks that its activity is saved.</summary>
public sealed class SessionTests
{
    private static readonly DateTimeOffset Start = new(2030, 6, 15, 5, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ASessionEndsAfterEightHoursEvenWhenUsed()
    {
        var end = Start.AddHours(8);
        var session = Started(SessionStage.Active);
        LastUsedAt(session, end.AddMinutes(-5));

        Assert.True(session.IsUsable(end.AddSeconds(-1)));
        Assert.False(session.IsUsable(end));
    }

    [Fact]
    public void AnUnfinishedSignInExpiresAfterTenMinutes()
    {
        var session = Started(SessionStage.MfaRequired);

        Assert.True(session.IsUsable(Start.AddMinutes(10).AddSeconds(-1)));
        Assert.False(session.IsUsable(Start.AddMinutes(10)));
    }

    private static Session Started(SessionStage stage) =>
        Session.Start(Guid.NewGuid(), stage, SessionAudience.Admin, Start).Session;

    /// <summary>Activity is written straight to the row, so this loads it as EF Core does.</summary>
    private static void LastUsedAt(Session session, DateTimeOffset time) =>
        typeof(Session).GetProperty(nameof(Session.LastActivityAt))!.SetValue(session, time);
}
