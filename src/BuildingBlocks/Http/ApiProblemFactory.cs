using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Http;

/// <summary>The only place that builds an <see cref="ApiProblem"/>, so the shape cannot drift between failure paths.</summary>
internal static class ApiProblemFactory
{
    private const string UnexpectedTitle = "An unexpected error occurred";

    public static ApiProblem FromErrors(HttpContext context, IReadOnlyList<Error> errors)
    {
        // A validation failure lists every field. Any other failure is reported alone, with the fields that caused it.
        var failure = errors.FirstOrDefault(error => error.Type != ErrorType.Validation);
        var fields = errors.Where(error => error.Type == ErrorType.Validation)
            .GroupBy(error => error.Field ?? "", StringComparer.Ordinal).ToDictionary(
                field => field.Key,
                IReadOnlyList<FieldError> (field) => [.. field.Select(error => new FieldError(error.Code, error.Message))],
                StringComparer.Ordinal);
        if (failure is null)
        {
            return Create(context, StatusCodes.Status400BadRequest, "validation_failed", "Request is not valid") with
            {
                Errors = fields
            };
        }

        var title = failure.Type == ErrorType.Unexpected ? UnexpectedTitle : failure.Message;
        return Create(context, ToStatusCode(failure.Type), failure.Code, title) with
        {
            Errors = fields.Count > 0 ? fields : null
        };
    }

    /// <summary>Builds the problem for a failure that has only a status code, such as an unknown route.</summary>
    public static ApiProblem FromStatusCode(HttpContext context, int statusCode)
    {
        var (code, title) = statusCode switch
        {
            StatusCodes.Status400BadRequest => ("bad_request", "Request could not be read"),
            StatusCodes.Status401Unauthorized => ("unauthorized", "Sign in to continue"),
            StatusCodes.Status403Forbidden => ("forbidden", "You do not have access"),
            StatusCodes.Status404NotFound => ("not_found", "The resource does not exist"),
            StatusCodes.Status405MethodNotAllowed => ("method_not_allowed", "The method is not supported"),
            StatusCodes.Status413PayloadTooLarge => ("payload_too_large", "Request is too large"),
            StatusCodes.Status415UnsupportedMediaType => ("unsupported_media_type", "The content type is not supported"),
            StatusCodes.Status429TooManyRequests => ("rate_limited", "Too many requests"),
            >= StatusCodes.Status500InternalServerError => ("server_error", UnexpectedTitle),
            _ => ("request_failed", "Request failed")
        };
        return Create(context, statusCode, code, title);
    }

    public static Task WriteAsync(HttpContext context, ApiProblem problem, CancellationToken cancellationToken)
    {
        context.Response.StatusCode = problem.Status;
        return context.Response.WriteAsJsonAsync(problem, options: null, ApiProblem.ContentType, cancellationToken);
    }

    private static ApiProblem Create(HttpContext context, int statusCode, string code, string title) =>
        new($"urn:origin:error:{code}", title, statusCode, code, Activity.Current?.Id ?? context.TraceIdentifier);

    private static int ToStatusCode(ErrorType type) => type switch
    {
        ErrorType.Validation or ErrorType.Rejected => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.RateLimited => StatusCodes.Status429TooManyRequests,
        ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status500InternalServerError
    };
}
