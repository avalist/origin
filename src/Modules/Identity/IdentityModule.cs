using System.Reflection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Identity.Features;
using Origin.Modules.Identity.Features.DeleteConsumerMail;
using Origin.Modules.Identity.Features.ReturnFromProvider;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity;

public sealed class IdentityModule : IModule
{
    public Assembly Assembly => typeof(IdentityModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddModuleDbContext<IdentityDbContext>(builder.Configuration, IdentityDbContext.Schema);
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.AddKeyProtection();
        builder.Services.AddIdentityCore<Account>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // The user name is the email address, which can hold characters that the default list refuses.
                options.User.AllowedUserNameCharacters = string.Empty;
                // Length only. The longest accepted password is checked where one is set.
                options.Password.RequiredLength = 12;
                options.Password.RequiredUniqueChars = 1;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<IdentityDbContext>()
            .AddUserStore<EncryptedUserStore>();
        builder.Services.AddSessionSecurity();
        builder.AddConsumerProviders(ProviderEvents.Set);
        builder.Services.AddScoped<IOperatorAdministration, OperatorAdministration>();
        builder.Services.AddScoped<IOperatorDirectory, OperatorDirectory>();
        builder.Services.AddScoped<IBrandAccounts, BrandAccounts>();
        // Created now, so that a wrong value stops the host.
        builder.Services.AddSingleton(new ConsumerEmailCodes(builder.Configuration));
        builder.Services.AddSingleton<ConsumerCodes>();
        builder.Services.AddScoped<ConsumerAddressHashes>();
        builder.Services.AddScoped<ConsumerCodeSteps>();
        builder.Services.AddScoped<IConsumerMail, ConsumerMailSource>();
        builder.Services.AddScoped<IConsumerContext, ConsumerContext>();
        builder.Services.AddRecoverySettings();
        builder.Services.AddOutbox<IdentityDbContext>()
            .AddEventHandler<ConsumerMailDue, ConsumerMailDueHandler, IdentityDbContext>("delete-consumer-mail");
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapAssemblyEndpoints(Assembly);

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<IdentityDbContext>(
            connectionString, IdentityDbContext.Schema, options => new IdentityDbContext(options), cancellationToken);
}
