using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.UnitTests.Results;

public sealed class ResultTests
{
    private static readonly Error Boom = Error.Conflict("boom", "Boom.");

    [Fact]
    public void SuccessAndFailureAreMutuallyExclusive()
    {
        var ok = Result<int>.Success(7);
        var fail = Result<int>.Failure(Boom);

        Assert.True(ok.IsSuccess);
        Assert.False(ok.IsFailure);
        Assert.Empty(ok.Errors);
        Assert.True(fail.IsFailure);
        Assert.Same(Boom, Assert.Single(fail.Errors));
        Assert.True(Result.Success().IsSuccess);
        Assert.True(Result.Failure(Boom).IsFailure);
    }

    [Fact]
    public void FailureWithoutErrorsIsRejected()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure(new List<Error>()));
        Assert.Throws<ArgumentException>(() => Result<int>.Failure(new List<Error>()));
    }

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
    public void PatternMatchingSeesTheUnionCases()
    {
        Result result = new Result.Ok();
        Result<string> resultWithValue = new Result<string>.Ok("hello");

        Assert.Equal("ok", Describe(result));
        Assert.Equal("hello", DescribeValue(resultWithValue));
        Assert.Equal("boom", Describe(Boom));
        Assert.Equal("boom", DescribeValue(Boom));

        static string Describe(Result outcome) => outcome switch
        {
            Result.Ok => "ok",
            Result.Fail fail => Assert.Single(fail.Errors).Code
        };

        static string DescribeValue(Result<string> outcome) => outcome switch
        {
            Result<string>.Ok ok => ok.Value,
            Result<string>.Fail fail => Assert.Single(fail.Errors).Code
        };
    }

    [Fact]
    public void NullPayloadIsStillASuccess()
    {
        var result = Result<string?>.Success(null);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Errors);
        Assert.True(result.TryGetValue(out var value));
        Assert.Null(value);
        Assert.Equal("missing", result.Match(payload => payload ?? "missing", _ => "failed"));
        Assert.True(result.Map(payload => payload is null).TryGetValue(out var mapped));
        Assert.True(mapped);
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

    [Fact]
    public void FailureKeepsItsOwnCopyOfTheErrors()
    {
        Error[] errors = [Boom];
        var result = Result.Failure(errors);
        var resultWithValue = Result<int>.Failure(errors);

        errors[0] = Error.NotFound("changed", "Changed.");

        Assert.Same(Boom, Assert.Single(result.Errors));
        Assert.Same(Boom, Assert.Single(resultWithValue.Errors));
    }
}
