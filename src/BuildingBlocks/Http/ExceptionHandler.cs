using System.Data.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Origin.BuildingBlocks.Http;

/// <summary>
/// Last-resort handler. The log gets the exception types, SQLSTATE and stack frames, never the exception itself,
/// because database and parsing messages can repeat submitted values. The client gets a generic problem and its trace ID.
/// </summary>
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
            LogFailure(logger, exception, problem.TraceId);
        else
            LogBadRequest(logger, statusCode, problem.TraceId);

        await ApiProblemFactory.WriteAsync(httpContext, problem, cancellationToken).ConfigureAwait(false);
        return true;
    }

    private static void LogFailure(ILogger logger, Exception exception, string problemTraceId)
    {
        if (!logger.IsEnabled(LogLevel.Error))
            return;

        var chain = new List<Exception>();
        for (var current = exception; current is not null; current = current.InnerException)
            chain.Add(current);

        LogException(
            logger,
            string.Join(" > ", chain.Select(item => item.GetType().FullName)),
            chain.OfType<DbException>().Select(item => item.SqlState).FirstOrDefault(state => state is not null),
            problemTraceId,
            string.Join(Environment.NewLine, chain.Select(item => item.StackTrace)));
    }

    [LoggerMessage(Level = LogLevel.Error, SkipEnabledCheck = true,
        Message = "Unhandled exception {ExceptionType}, SQLSTATE {SqlState}. Trace {ProblemTraceId}\n{ExceptionStackTrace}")]
    private static partial void LogException(
        ILogger logger, string exceptionType, string? sqlState, string problemTraceId, string exceptionStackTrace);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Unreadable request: status {StatusCode}. Trace {ProblemTraceId}")]
    private static partial void LogBadRequest(ILogger logger, int statusCode, string problemTraceId);
}
