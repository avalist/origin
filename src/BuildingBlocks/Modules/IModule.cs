using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace Origin.BuildingBlocks.Modules;

/// <summary>
/// The only surface a module exposes to a host. Hosts compose modules from a single list, so adding a module
/// does not change registration or endpoint mapping code.
/// </summary>
public interface IModule
{
    /// <summary>Assembly scanned for endpoints, message handlers and validators.</summary>
    Assembly Assembly { get; }

    void Register(IHostApplicationBuilder builder);

    void MapEndpoints(IEndpointRouteBuilder endpoints);

    /// <summary>Applies the module's migrations. Only the MigrationService calls this, with the migration role.</summary>
    Task MigrateAsync(string connectionString, CancellationToken cancellationToken);
}
