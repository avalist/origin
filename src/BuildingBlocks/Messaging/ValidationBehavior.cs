using System.Text.Json;
using FluentValidation;
using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Messaging;

/// <summary>
/// Runs every registered <see cref="IValidator{T}"/> for the request and returns a failure result instead of
/// calling the handler when any rule fails. The container only builds this for responses that can represent
/// a failure (<see cref="IFailureFactory{TSelf}"/>); <see cref="MessagingExtensions"/> rejects validators for
/// any other request at startup.
/// </summary>
internal sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : IFailureFactory<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        List<Error> errors = [];
        foreach (var validator in validators)
        {
            var validation = await validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            errors.AddRange(validation.Errors.Select(failure =>
                Error.Validation(failure.ErrorCode, failure.ErrorMessage, ToCamelCasePath(failure.PropertyName))));
        }

        return errors.Count == 0 ? await next().ConfigureAwait(false) : TResponse.CreateFailure(errors);
    }

    private static string ToCamelCasePath(string path) =>
        string.Join('.', path.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
