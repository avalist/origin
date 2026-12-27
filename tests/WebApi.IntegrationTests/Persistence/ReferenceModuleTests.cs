using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.ReferenceModule;
using Origin.WebApi.IntegrationTests.ReferenceModule.Features.CreateItem;
using Origin.WebApi.IntegrationTests.ReferenceModule.Features.GetItem;

namespace Origin.WebApi.IntegrationTests.Persistence;

/// <summary>Runs a whole slice: module registration, dispatch, validation and the database.</summary>
public sealed class ReferenceModuleTests(DatabaseFixture database) : DatabaseTest(database)
{
    [Fact]
    public async Task CommandAndQueryWorkThroughTheModule()
    {
        using var host = CreateHost();

        var created = await SendAsync(host, new CreateItemCommand("kettle", 2));
        Assert.True(created.TryGetValue(out var id));
        var found = await SendAsync(host, new GetItemQuery(id));

        Assert.True(found.TryGetValue(out var item));
        Assert.Equal(new ItemResponse(id, "kettle", 2), item);
    }

    [Fact]
    public async Task ExpectedFailuresAreReturnedAsErrors()
    {
        using var host = CreateHost();
        await SendAsync(host, new CreateItemCommand("kettle", 2));

        var duplicate = await SendAsync(host, new CreateItemCommand("kettle", 1));
        var invalid = await SendAsync(host, new CreateItemCommand("", -1));
        var missing = await SendAsync(host, new GetItemQuery(Guid.Empty));

        Assert.Equal(ErrorType.Conflict, Assert.Single(duplicate.Errors).Type);
        Assert.Equal(["name", "quantity"], invalid.Errors.Select(error => error.Field));
        Assert.Equal(ErrorType.NotFound, Assert.Single(missing.Errors).Type);
    }

    private IHost CreateHost()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        builder.Configuration.AddInMemoryCollection([new("ConnectionStrings:businessdb", Database.App)]);
        var module = new ReferenceTestModule();
        module.Register(builder);
        builder.Services.AddMessaging(module.Assembly);
        return builder.Build();
    }

    private static async Task<TResponse> SendAsync<TResponse>(IHost host, IRequest<TResponse> request)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request, CancellationToken);
    }
}
