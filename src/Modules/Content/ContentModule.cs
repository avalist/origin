using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Content.Features.EarlierStorefront;
using Origin.Modules.Content.Features.GetStorefront;
using Origin.Modules.Content.Features.PreviewStorefront;
using Origin.Modules.Content.Features.PublicShop;
using Origin.Modules.Content.Features.PublishedStorefront;
using Origin.Modules.Content.Features.PublishStorefront;
using Origin.Modules.Content.Features.SaveStorefront;
using Origin.Modules.Content.Features.Shared;
using Origin.Modules.Content.Features.StorefrontChoices;
using Origin.Modules.Content.Features.StorefrontImages;
using Origin.Modules.Content.Infrastructure;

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
        builder.Services.AddScoped<StorefrontReader>();
        builder.Services.AddScoped<PublishedImages>();
        builder.Services.AddScoped<PublicStorefronts>();
        builder.Services.AddScoped<IPublicStorefronts>(services => services.GetRequiredService<PublicStorefronts>());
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
        EarlierStorefrontEndpoints.MapEndpoint(storefront);
        GetStorefrontEndpoint.MapEndpoint(storefront);
        SaveStorefrontEndpoint.MapEndpoint(storefront);
        StorefrontImageEndpoints.MapEndpoint(storefront);
        PreviewStorefrontEndpoint.MapEndpoint(storefront);
        StorefrontChoiceEndpoints.MapEndpoint(storefront);
        PublishStorefrontEndpoint.MapEndpoint(storefront);

        var published = endpoints.MapGroup("/admin/brands/{id:guid}/storefront")
            .RequirePermission(Permissions.EnforcementManage)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden);
        GetPublishedStorefrontEndpoint.MapEndpoint(published);
        OpenPublishedImageEndpoints.MapAdminEndpoint(published);
        OpenPublishedImageEndpoints.MapPublicEndpoint(endpoints);
        GetPublicShopEndpoint.MapEndpoint(endpoints);
        VisitShopChannelEndpoint.MapEndpoint(endpoints);
    }

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<ContentDbContext>(
            connectionString, ContentDbContext.Schema, options => new(options), cancellationToken);
}
