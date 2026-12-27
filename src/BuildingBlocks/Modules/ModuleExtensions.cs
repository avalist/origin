using System.Reflection;
using Microsoft.AspNetCore.Routing;

namespace Origin.BuildingBlocks.Modules;

public static class ModuleExtensions
{
#pragma warning disable S3011 // Reflection targets this class's own private generic helper.
    private static readonly MethodInfo MapEndpointMethod = typeof(ModuleExtensions)
        .GetMethod(nameof(MapEndpoint), BindingFlags.NonPublic | BindingFlags.Static)!;
#pragma warning restore S3011

    /// <summary>Maps every endpoint in the assembly onto the supplied route builder.</summary>
    public static void MapAssemblyEndpoints(this IEndpointRouteBuilder endpoints, Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentNullException.ThrowIfNull(assembly);

        foreach (var endpointType in assembly.DefinedTypes
                     .Where(type => type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters &&
                         typeof(IEndpoint).IsAssignableFrom(type))
                     .OrderBy(type => type.FullName, StringComparer.Ordinal))
        {
            var mapEndpoint = MapEndpointMethod.MakeGenericMethod(endpointType.AsType())
                .CreateDelegate<Action<IEndpointRouteBuilder>>();
            mapEndpoint(endpoints);
        }
    }

    private static void MapEndpoint<TEndpoint>(IEndpointRouteBuilder endpoints) where TEndpoint : IEndpoint =>
        TEndpoint.MapEndpoint(endpoints);
}
