using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Marketing;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Reporting.Features.CloseMonth;
using Origin.Modules.Reporting.Features.DeleteConsumerPairs;
using Origin.Modules.Reporting.Infrastructure;
using Origin.Modules.Reporting.Infrastructure.Persistence;

namespace Origin.Modules.Reporting;

public sealed class ReportingModule : IModule
{
    public Assembly Assembly => typeof(ReportingModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var services = builder.Services;
        services.AddModuleDbContext<ReportingDbContext>(builder.Configuration, ReportingDbContext.Schema);
        services.TryAddSingleton(TimeProvider.System);
        services.AddRecoverySettings();
        services.AddHttpContextAccessor();
        services.AddMetrics().AddSingleton<MarketingMetrics>();
        services.AddSingleton<PendingCounts>();
        services.AddSingleton<PairSaver>();
        services.AddScoped<IMarketingCounts, MarketingCounts>();
        // The worker registers this too, but it serves no visitors and so never has anything to save.
        services.AddHostedService<CountSaver>();
        services.AddOutbox<ReportingDbContext>()
            .AddEventHandler<MonthDue, MonthDueHandler, ReportingDbContext>("close-month")
            .AddEventHandler<ConsumerDeleted, ConsumerDeletedHandler, ReportingDbContext>("delete-consumer-pairs");
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapAssemblyEndpoints(Assembly);

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<ReportingDbContext>(
            connectionString, ReportingDbContext.Schema, options => new ReportingDbContext(options), cancellationToken);
}
