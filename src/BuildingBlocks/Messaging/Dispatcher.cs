using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace Origin.BuildingBlocks.Messaging;

internal sealed class Dispatcher(IServiceProvider services) : ISender
{
    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var invoker = RequestInvoker<TResponse>.Instances.GetOrAdd(request.GetType(), static type =>
            (RequestInvoker<TResponse>)Activator.CreateInstance(typeof(RequestInvoker<,>).MakeGenericType(type, typeof(TResponse)))!);
        return invoker.Invoke(request, services, cancellationToken);
    }

    private abstract class RequestInvoker<TResponse>
    {
        public static readonly ConcurrentDictionary<Type, RequestInvoker<TResponse>> Instances = new();

        public abstract Task<TResponse> Invoke(IRequest<TResponse> request, IServiceProvider provider, CancellationToken cancellationToken);
    }

    private sealed class RequestInvoker<TRequest, TResponse> : RequestInvoker<TResponse> where TRequest : IRequest<TResponse>
    {
        public override async Task<TResponse> Invoke(
            IRequest<TResponse> request, IServiceProvider provider, CancellationToken cancellationToken)
        {
            var message = (TRequest)request;
            var handler = provider.GetRequiredService<IRequestHandler<TRequest, TResponse>>();

            RequestHandlerDelegate<TResponse> pipeline = () => handler.Handle(message, cancellationToken);
            foreach (var behavior in provider.GetServices<IPipelineBehavior<TRequest, TResponse>>().Reverse())
            {
                var next = pipeline;
                pipeline = () => behavior.Handle(message, next, cancellationToken);
            }

            return await pipeline().ConfigureAwait(false);
        }
    }
}
