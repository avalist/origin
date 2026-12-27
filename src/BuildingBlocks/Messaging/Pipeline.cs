namespace Origin.BuildingBlocks.Messaging;

/// <summary>Invokes the next behavior in the pipeline, or the request handler when none is left.</summary>
public delegate Task<TResponse> RequestHandlerDelegate<TResponse>();

/// <summary>
/// Cross-cutting step wrapped around a request handler (validation, logging, transactions...).
/// Behaviors run in registration order: the first registered is the outermost.
/// </summary>
public interface IPipelineBehavior<in TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken);
}
