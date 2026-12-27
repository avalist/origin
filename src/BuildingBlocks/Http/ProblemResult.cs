using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Results;
using IHttpResult = Microsoft.AspNetCore.Http.IResult;

namespace Origin.BuildingBlocks.Http;

/// <summary>Writes expected failures as an <see cref="ApiProblem"/>.</summary>
internal sealed partial class ProblemResult(IReadOnlyList<Error> errors) : IHttpResult
{
    public Task ExecuteAsync(HttpContext httpContext)
    {
        var problem = ApiProblemFactory.FromErrors(httpContext, errors);
        var logger = httpContext.RequestServices.GetRequiredService<ILogger<ProblemResult>>();
        if (problem.Errors is not null && logger.IsEnabled(LogLevel.Information))
        {
            // Names and codes only. Messages and values stay out of the logs.
            var fields = string.Join(", ", errors.Select(error => $"{error.Field}:{error.Code}"));
            LogValidation(logger, fields, problem.TraceId);
        }
        else if (problem.Status >= StatusCodes.Status500InternalServerError)
        {
            LogUnexpected(logger, problem.Code, problem.TraceId);
        }

        return ApiProblemFactory.WriteAsync(httpContext, problem, httpContext.RequestAborted);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Validation failed: {Fields}. Trace {ProblemTraceId}")]
    private static partial void LogValidation(ILogger logger, string fields, string problemTraceId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Request failed unexpectedly: {Code}. Trace {ProblemTraceId}")]
    private static partial void LogUnexpected(ILogger logger, string code, string problemTraceId);
}
