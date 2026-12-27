using Origin.BuildingBlocks.Results;
using IHttpResult = Microsoft.AspNetCore.Http.IResult;

namespace Origin.BuildingBlocks.Http;

/// <summary>Turns a <see cref="Result"/> into an HTTP response: the caller shapes success, errors map by type.</summary>
public static class ResultHttpExtensions
{
    public static IHttpResult ToHttpResult(this Result result, Func<IHttpResult> onSuccess) =>
        result.Match(onSuccess, errors => new ProblemResult(errors));

    public static IHttpResult ToHttpResult<TValue>(this Result<TValue> result, Func<TValue, IHttpResult> onSuccess) =>
        result.Match(onSuccess, errors => new ProblemResult(errors));
}
