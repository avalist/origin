using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Origin.Modules.Identity;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.WebApi.IntegrationTests.Identity;

/// <summary>The Identity module's own services, for reading and writing accounts as the API would.</summary>
internal sealed class IdentityServices : IDisposable
{
    private readonly IHost _host;
    private readonly IServiceScope _scope;

    public IdentityServices(string connectionString)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            EnvironmentName = Environments.Development,
            DisableDefaults = true
        });
        builder.Configuration.AddInMemoryCollection([new("ConnectionStrings:businessdb", connectionString)]);
        new IdentityModule().Register(builder);
        _host = builder.Build();
        _scope = _host.Services.CreateScope();
    }

    public UserManager<Account> Accounts => _scope.ServiceProvider.GetRequiredService<UserManager<Account>>();

    public IdentityDbContext Context => _scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

    public void Dispose()
    {
        _scope.Dispose();
        _host.Dispose();
    }
}
