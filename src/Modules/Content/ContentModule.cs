using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Content.Features.GetStorefront;
using Origin.Modules.Content.Features.PreviewStorefront;
using Origin.Modules.Content.Features.PublishStorefront;
using Origin.Modules.Content.Features.SaveStorefront;
using Origin.Modules.Content.Features.Shared;
using Origin.Modules.Content.Features.StorefrontChoices;
using Origin.Modules.Content.Features.StorefrontImages;
using Origin.Modules.Content.Infrastructure;
using Origin.Modules.Content.Infrastructure.Cms;

namespace Origin.Modules.Content;

public sealed class ContentModule : IModule
{
    public Assembly Assembly => typeof(ContentModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddModuleDbContext<ContentDbContext>(builder.Configuration, ContentDbContext.Schema);
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddRecoverySettings();
        builder.Services.AddScoped<StorefrontAccess>();
        builder.Services.AddStorefrontImages(builder.Configuration);
        builder.Services.AddOptions<CmsOptions>().Bind(builder.Configuration.GetSection(CmsOptions.Section)).ValidateOnStart();
        builder.Services.AddSingleton<IValidateOptions<CmsOptions>, CmsOptionsValidator>();
        builder.Services.AddSingleton<CmsClient>();
        builder.Services.AddOutbox<ContentDbContext>()
            .AddEventHandler<ReservationExpired, ReservationExpiredHandler, ContentDbContext>("expire-storefront-image")
            .AddEventHandler<ImageRemoved, ImageRemovedHandler, ContentDbContext>("delete-storefront-image")
            .AddEventHandler<StorefrontPublishRequested, StorefrontPublishRequestedHandler, ContentDbContext>("acknowledge-storefront")
            .AddEventHandler<StorefrontPublishOverdue, StorefrontPublishOverdueHandler, ContentDbContext>("expire-storefront-publication");
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        if (!endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
            return;

        var storefront = endpoints.MapGroup("/brand/storefront")
            .RequireBrandRight(BrandRights.StorefrontManage)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden);
        GetStorefrontEndpoint.MapEndpoint(storefront);
        SaveStorefrontEndpoint.MapEndpoint(storefront);
        StorefrontImageEndpoints.MapEndpoint(storefront);
        PreviewStorefrontEndpoint.MapEndpoint(storefront);
        StorefrontChoiceEndpoints.MapEndpoint(storefront);
        PublishStorefrontEndpoint.MapEndpoint(storefront);
    }

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<ContentDbContext>(
            connectionString, ContentDbContext.Schema, options => new(options), cancellationToken);
}
