using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Origin.BuildingBlocks.Http;

/// <summary>Last-resort handler. The exception goes to the log; the client gets only a generic problem and its trace ID.</summary>
internal sealed partial class ExceptionHandler(ILogger<ExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // The server throws this for requests it cannot read, such as a body over the size limit.
        var statusCode = exception is BadHttpRequestException badRequest
            ? badRequest.StatusCode
            : StatusCodes.Status500InternalServerError;
        var problem = ApiProblemFactory.FromStatusCode(httpContext, statusCode);

        if (statusCode >= StatusCodes.Status500InternalServerError)
            LogException(logger, problem.TraceId, exception);
        else
            LogBadRequest(logger, statusCode, problem.TraceId);

        await ApiProblemFactory.WriteAsync(httpContext, problem, cancellationToken).ConfigureAwait(false);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception. Trace {ProblemTraceId}")]
    private static partial void LogException(ILogger logger, string problemTraceId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Unreadable request: status {StatusCode}. Trace {ProblemTraceId}")]
    private static partial void LogBadRequest(ILogger logger, int statusCode, string problemTraceId);
}
