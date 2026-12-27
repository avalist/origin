using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Messaging;

public static class MessagingExtensions
{
    /// <summary>Registers the sender, and every request handler and validator found in the assemblies.</summary>
    /// <exception cref="InvalidOperationException">
    /// A request has more than one handler, or a validator targets a request whose response cannot represent a failure.
    /// </exception>
    public static IServiceCollection AddMessaging(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assemblies);
        if (assemblies.Length == 0)
            throw new ArgumentException("Supply at least one assembly to scan for message handlers and validators.", nameof(assemblies));

        // FluentValidation has only process-wide settings.
        ValidatorOptions.Global.MessageFormatterFactory = static () => new SafeMessageFormatter();

        foreach (var implementation in assemblies.Distinct()
                     .SelectMany(assembly => assembly.DefinedTypes)
                     .Where(type => type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters)
                     .OrderBy(type => type.FullName, StringComparer.Ordinal))
        {
            services.AddMessageContracts(implementation);
        }

        // Outermost first. Add further behaviors to the container after AddMessaging to run them inside validation.
        services.TryAddEnumerable(ServiceDescriptor.Transient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>)));
        services.TryAddScoped<ISender, Dispatcher>();
        return services;
    }

    private static void AddMessageContracts(this IServiceCollection services, TypeInfo implementation)
    {
        foreach (var contract in implementation.ImplementedInterfaces.Where(type => type.IsGenericType))
        {
            var definition = contract.GetGenericTypeDefinition();
            if (definition == typeof(IRequestHandler<,>))
            {
                var registered = services.FirstOrDefault(service => service.ServiceType == contract && !service.IsKeyedService);
                if (registered is not null && registered.ImplementationType != implementation.AsType())
                    throw new InvalidOperationException($"Multiple handlers registered for request '{contract.GenericTypeArguments[0]}'.");

                services.TryAddTransient(contract, implementation.AsType());
            }
            else if (definition == typeof(IValidator<>))
            {
                EnsureValidationCanFail(contract.GenericTypeArguments[0], implementation);
                services.TryAddEnumerable(ServiceDescriptor.Transient(contract, implementation.AsType()));
            }
        }
    }

    // Validation would otherwise be skipped silently, because the container cannot build the behavior.
    private static void EnsureValidationCanFail(Type validated, TypeInfo validator)
    {
        var response = validated.GetInterfaces()
            .FirstOrDefault(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IRequest<>))
            ?.GenericTypeArguments[0];

        if (response is not null && !response.GetInterfaces().Any(type =>
                type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IFailureFactory<>)))
        {
            throw new InvalidOperationException(
                $"Validator '{validator}' cannot run: '{validated}' returns '{response}', which cannot represent a failure. Return a Result.");
        }
    }
}
