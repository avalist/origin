using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Engagement.Features.DeleteConsumerSaves;
using Origin.Modules.Engagement.Features.Shared;
using Origin.Modules.Engagement.Infrastructure;
using Origin.Modules.Engagement.Infrastructure.Persistence;

namespace Origin.Modules.Engagement;

public sealed class EngagementModule : IModule
{
    public Assembly Assembly => typeof(EngagementModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var services = builder.Services;
        services.AddModuleDbContext<EngagementDbContext>(builder.Configuration, EngagementDbContext.Schema);
        services.TryAddSingleton(TimeProvider.System);
        services.AddRecoverySettings();
        services.AddScoped<ShownBrands>();
        services.AddScoped<UpdateAccess>();
        services.AddScoped<UpdateReader>();
        services.AddScoped<IBrandUpdates, BrandUpdates>();
        services.AddOutbox<EngagementDbContext>()
            .AddEventHandler<ConsumerDeleted, ConsumerDeletedHandler, EngagementDbContext>("delete-consumer-saves");
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        if (endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
            endpoints.MapAssemblyEndpoints(Assembly);
    }

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<EngagementDbContext>(
            connectionString, EngagementDbContext.Schema, options => new(options), cancellationToken);
}
