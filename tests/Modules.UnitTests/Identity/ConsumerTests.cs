using Origin.Modules.Identity.Domain;

namespace Origin.Modules.UnitTests.Identity;

/// <summary>US-001-AC03 and US-002-AC03: when a code and a session of a consumer end, and how long a sign-in is fresh.</summary>
public sealed class ConsumerTests
{
    private static readonly DateTimeOffset Start = new(2030, 6, 15, 5, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ASessionEndsAfterThirtyDaysWithoutUse()
    {
        var session = Session();

        Assert.True(session.IsUsable(Start.AddDays(30).AddSeconds(-1)));
        Assert.False(session.IsUsable(Start.AddDays(30)));
    }

    [Fact]
    public void ASessionEndsAfterNinetyDaysEvenWhenUsed()
    {
        var session = Session();
        Set(session, nameof(ConsumerSession.LastUsedAt), Start.AddDays(89));

        Assert.True(session.IsUsable(Start.AddDays(90).AddSeconds(-1)));
        Assert.False(session.IsUsable(Start.AddDays(90)));
    }

    [Fact]
    public void ASignInIsFreshForFifteenMinutes()
    {
        var session = Session();

        Assert.True(session.IsFresh(Start.AddMinutes(15).AddSeconds(-1)));
        Assert.False(session.IsFresh(Start.AddMinutes(15)));
    }

    [Fact]
    public void ACodeWorksForTenMinutesAndFiveTries()
    {
        var (_, code) = ConsumerCode.Create("someone@example.test", "encrypted", Start);

        Assert.True(code.IsUsable(Start.AddMinutes(10).AddSeconds(-1)));
        Assert.False(code.IsUsable(Start.AddMinutes(10)));
        Set(code, nameof(ConsumerCode.Tries), 5);
        Assert.False(code.IsUsable(Start));
    }

    private static ConsumerSession Session() => ConsumerSession.Start(Guid.NewGuid(), Start).Session;

    /// <summary>These are written straight to the row, so this loads them as EF Core does.</summary>
    private static void Set<T>(T row, string property, object value) => typeof(T).GetProperty(property)!.SetValue(row, value);
}
