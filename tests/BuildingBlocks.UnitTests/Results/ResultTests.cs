using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.UnitTests.Results;

public sealed class ResultTests
{
    private static readonly Error Boom = Error.Conflict("boom", "Boom.");

    [Fact]
    public void MatchMapAndTryGetValueFollowTheCase()
    {
        Result<int> ok = 21;
        Result<int> fail = Boom;

        Assert.Equal("21", ok.Match(value => value.ToString(), _ => "failed"));
        Assert.Equal("failed", fail.Match(value => value.ToString(), _ => "failed"));
        Assert.True(ok.Map(value => value * 2).TryGetValue(out var doubled));
        Assert.Equal(42, doubled);
        Assert.False(fail.Map(value => value * 2).TryGetValue(out _));
        Assert.Same(Boom, Assert.Single(fail.Map(value => value * 2).Errors));
    }

    [Fact]
    public void DefaultResultsHaveNoOutcome()
    {
        var result = default(Result);
        var resultWithValue = default(Result<int>);

        Assert.Throws<InvalidOperationException>(() => result.IsSuccess);
        Assert.Throws<InvalidOperationException>(() => result.IsFailure);
        Assert.Throws<InvalidOperationException>(() => result.Errors);

        Assert.Throws<InvalidOperationException>(() => resultWithValue.IsSuccess);
        Assert.Throws<InvalidOperationException>(() => resultWithValue.IsFailure);
        Assert.Throws<InvalidOperationException>(() => resultWithValue.Errors);
        Assert.Throws<InvalidOperationException>(() => resultWithValue.TryGetValue(out _));
        Assert.Throws<InvalidOperationException>(() => resultWithValue.Map(value => value * 2));
    }
}
