using Origin.BuildingBlocks.Outbox;

namespace Origin.BuildingBlocks.UnitTests.Outbox;

public sealed class OutboxOptionsTests
{
    [Theory]
    [InlineData(1, 30)]
    [InlineData(2, 60)]
    [InlineData(5, 480)]
    [InlineData(7, 1920)]
    [InlineData(50, 3600)]
    public void DelaysDoubleUpToTheLimitWithSomeVariation(int failedAttempts, int seconds)
    {
        var options = new OutboxOptions();

        Assert.Equal(seconds, options.DelayAfter(failedAttempts, 0.5).TotalSeconds, 0.001);
        Assert.Equal(seconds * 0.8, options.DelayAfter(failedAttempts, 0).TotalSeconds, 0.001);
        Assert.Equal(Math.Min(seconds * 1.2, 3600), options.DelayAfter(failedAttempts, 1).TotalSeconds, 0.001);
    }

    [Fact]
    public void DefaultsAreValidForUpToThreeHandlers()
    {
        Assert.Null(new OutboxOptions().Problem(mostHandlersForOneEvent: 3));
        Assert.Contains("lease", new OutboxOptions().Problem(mostHandlersForOneEvent: 4), StringComparison.Ordinal);
    }

    [Fact]
    public void LimitsThatCannotWorkAreRefused()
    {
        Assert.NotNull(new OutboxOptions { PollInterval = TimeSpan.Zero }.Problem(1));
        Assert.NotNull(new OutboxOptions { Concurrency = 0 }.Problem(1));
        Assert.NotNull(new OutboxOptions { MaxAttempts = 0 }.Problem(1));
        Assert.NotNull(new OutboxOptions { MaxConnections = 8 }.Problem(1));
        Assert.NotNull(new OutboxOptions { Lease = TimeSpan.FromSeconds(30) }.Problem(1));
    }

    [Theory]
    [InlineData("Has Spaces")]
    [InlineData("name@example.test")]
    [InlineData("")]
    public void FailureCodesAreFixedLabels(string code) =>
        Assert.ThrowsAny<ArgumentException>(() => new EventFailedException(code));
}
