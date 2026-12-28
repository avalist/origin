using Origin.BuildingBlocks.Outbox;

namespace Origin.BuildingBlocks.UnitTests.Outbox;

public sealed class OutboxOptionsTests
{
    [Fact]
    public void DelaysDoubleUpToTheLimitWithSomeVariation()
    {
        var options = new OutboxOptions();

        Assert.Equal(60, options.DelayAfter(2, 0.5).TotalSeconds, 0.001);
        Assert.Equal(48, options.DelayAfter(2, 0).TotalSeconds, 0.001);
        Assert.Equal(3600, options.DelayAfter(50, 1).TotalSeconds, 0.001);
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

    [Fact]
    public void FailureCodesAreFixedLabels() =>
        Assert.ThrowsAny<ArgumentException>(() => new EventFailedException("name@example.test"));
}
