using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.CampaignOptions;
using Origin.Modules.Campaigns.Features.CampaignUse;
using Origin.Modules.Campaigns.Features.ChangeCampaign;
using Origin.Modules.Campaigns.Features.ChangeSeason;
using Origin.Modules.Campaigns.Features.CreateCampaign;
using Origin.Modules.Campaigns.Features.CreateSeason;
using Origin.Modules.Campaigns.Features.DecideCampaign;
using Origin.Modules.Campaigns.Features.DeleteCampaign;
using Origin.Modules.Campaigns.Features.DeleteSeason;
using Origin.Modules.Campaigns.Features.GetCampaign;
using Origin.Modules.Campaigns.Features.ListCampaigns;
using Origin.Modules.Campaigns.Features.ListSentCampaigns;
using Origin.Modules.Campaigns.Features.PublicCampaigns;
using Origin.Modules.Campaigns.Features.ReadSeasons;
using Origin.Modules.Campaigns.Features.ReportOutdated;
using Origin.Modules.Campaigns.Features.ReviewCampaign;
using Origin.Modules.Campaigns.Features.SendCampaign;
using Origin.Modules.Campaigns.Features.Shared;
using Origin.Modules.Campaigns.Features.SwitchSeason;
using Origin.Modules.Campaigns.Features.WithdrawCampaign;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns;

public sealed class CampaignsModule : IModule
{
    public Assembly Assembly => typeof(CampaignsModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var services = builder.Services;
        services.AddModuleDbContext<CampaignsDbContext>(builder.Configuration, CampaignsDbContext.Schema);
        services.TryAddSingleton(TimeProvider.System);
        services.AddRecoverySettings();
        services.AddOptions<CampaignSettings>().Bind(builder.Configuration.GetSection(CampaignSettings.Section))
            .Validate(settings => settings.IsValid,
                $"{CampaignSettings.Section}: BookingDays must be at least 15 and OpenLimit positive.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<CampaignSettings>>().Value);
        services.AddScoped<CampaignAccess>();
        services.AddScoped<CampaignReader>();
        services.AddScoped<ShownParts>();
        services.AddScoped<SeasonStore>();
        services.AddOutbox<CampaignsDbContext>()
            .AddEventHandler<ListingPublished, ListingPublishedHandler, CampaignsDbContext>("outdated-campaigns");
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        if (!endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
            return;

        GetPublicCampaignsEndpoint.MapEndpoint(endpoints);

        var campaigns = endpoints.MapGroup("/brand/campaigns")
            .RequireBrandOwner()
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden);
        ListCampaignsEndpoint.MapEndpoint(campaigns);
        CampaignOptionEndpoints.MapEndpoint(campaigns);
        CreateCampaignEndpoint.MapEndpoint(campaigns);
        GetCampaignEndpoint.MapEndpoint(campaigns);
        ChangeCampaignEndpoint.MapEndpoint(campaigns);
        DeleteCampaignEndpoint.MapEndpoint(campaigns);
        SendCampaignEndpoint.MapEndpoint(campaigns);
        WithdrawCampaignEndpoints.MapEndpoint(campaigns);

        GetCampaignUseEndpoint.MapEndpoint(endpoints);

        var sent = endpoints.MapGroup("/admin")
            .RequirePermission(Permissions.CampaignDecide)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden);
        ListSentCampaignsEndpoint.MapEndpoint(sent);
        ReviewCampaignEndpoints.MapEndpoint(sent);
        DecideCampaignEndpoint.MapEndpoint(sent);

        var seasons = endpoints.MapGroup("/admin/seasons")
            .RequirePermission(Permissions.CampaignDecide)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden);
        ReadSeasonsEndpoints.MapEndpoint(seasons);
        CreateSeasonEndpoint.MapEndpoint(seasons);
        ChangeSeasonEndpoint.MapEndpoint(seasons);
        DeleteSeasonEndpoint.MapEndpoint(seasons);
        SwitchSeasonEndpoints.MapEndpoint(seasons);
    }

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<CampaignsDbContext>(
            connectionString, CampaignsDbContext.Schema, options => new(options), cancellationToken);
}
