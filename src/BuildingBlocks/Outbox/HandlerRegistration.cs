using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

namespace Origin.BuildingBlocks.Outbox;

internal abstract class HandlerRegistration(string eventType, string name, Type contextType)
{
    public string EventType => eventType;

    public string Name => name;

    public Type ContextType => contextType;

    public abstract Task HandleAsync(
        IServiceProvider services, string payload, EventDelivery delivery, CancellationToken cancellationToken);
}

internal sealed class HandlerRegistration<TEvent, THandler>(string name, Type contextType)
    : HandlerRegistration(TEvent.EventType, name, contextType)
    where TEvent : IIntegrationEvent
    where THandler : class, IEventHandler<TEvent>
{
    public override Task HandleAsync(
        IServiceProvider services, string payload, EventDelivery delivery, CancellationToken cancellationToken)
    {
        var integrationEvent = JsonSerializer.Deserialize<TEvent>(payload, JsonSerializerOptions.Web)
            ?? throw new JsonException();
        return services.GetRequiredService<THandler>().HandleAsync(integrationEvent, delivery, cancellationToken);
    }
}

internal sealed class HandlerRegistry
{
    private readonly ILookup<string, HandlerRegistration> _handlers;

    public HandlerRegistry(IEnumerable<HandlerRegistration> registrations)
    {
        var all = registrations.ToList();
        // Two handlers with one name would share receipts, so one of them would never run.
        var repeated = all.GroupBy(handler => (handler.EventType, handler.Name)).FirstOrDefault(group => group.Count() > 1);
        if (repeated is not null)
            throw new InvalidOperationException($"More than one handler of '{repeated.Key.EventType}' is named '{repeated.Key.Name}'.");

        _handlers = all.ToLookup(handler => handler.EventType, StringComparer.Ordinal);
    }

    public int MostForOneEvent => _handlers.Select(group => group.Count()).DefaultIfEmpty().Max();

    public IReadOnlyList<HandlerRegistration> For(string eventType) => [.. _handlers[eventType]];
}
