using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Invitations;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.CheckInactivity;
using Origin.Modules.Seller.Features.DeleteEvidence;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller;

public sealed class SellerModule : IModule
{
    public Assembly Assembly => typeof(SellerModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var services = builder.Services;
        services.AddModuleDbContext<SellerDbContext>(builder.Configuration, SellerDbContext.Schema);
        services.TryAddSingleton(TimeProvider.System);
        services.AddPrivateFiles(builder.Configuration);
        services.AddScoped<IBrandDirectory, BrandDirectory>();
        services.AddScoped<IVerifiedBrands, VerifiedBrands>();
        services.AddScoped<IRestrictions, Restrictions>();
        services.AddScoped<IDiscoverableBrands, DiscoverableBrands>();
        services.AddScoped<IShopAddresses, ShopAddresses>();
        services.AddScoped<IBrandOwners, BrandOwners>();
        services.AddOptions<BrandInactivity>().Bind(builder.Configuration.GetSection(BrandInactivity.Section))
            .Validate(limits => limits.IsValid,
                $"{BrandInactivity.Section}: both periods must be positive, and the warning shorter than the limit.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<BrandInactivity>>().Value);
        services.AddScoped<BrandContext>();
        services.AddScoped<IBrandContext>(provider => provider.GetRequiredService<BrandContext>());
        services.AddScoped<IAuthorizationHandler, BrandAccessHandler>();
        // Built now, so that a wrong portal or storefront address stops the host.
        services.AddSingleton(new BrandPortal(builder.Configuration, builder.Environment));
        services.AddSingleton(new StorefrontSite(builder.Configuration, builder.Environment));
        services.AddSingleton(AgreementVersions.Released);
        services.AddSingleton<InvitationTokens>();
        services.AddScoped<IInvitationMail, InvitationMailSource>();
        services.AddScoped<InvitationChanges>();
        services.AddScoped<InvitationLinks>();
        services.AddOutbox<SellerDbContext>()
            .AddEventHandler<EvidenceRemoved, EvidenceRemovedHandler, SellerDbContext>("delete-evidence")
            .AddEventHandler<BrandInactivityCheck, BrandInactivityCheckHandler, SellerDbContext>("check-inactivity");
        services.AddOutboxAdministration();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapAssemblyEndpoints(Assembly);

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<SellerDbContext>(
            connectionString, SellerDbContext.Schema, options => new SellerDbContext(options), cancellationToken);
}
