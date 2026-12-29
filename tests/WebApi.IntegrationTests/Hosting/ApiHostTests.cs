extern alias WebApi;

using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Hosting;

public sealed class ApiHostTests(DatabaseFixture server)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ApiDoesNotMigrateAtStartup()
    {
        await using var database = await server.CreateDatabaseAsync(migrated: false);
        await using var factory = CreateFactory(database.App);
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, await StatusAsync(client, "/health"));
        Assert.Empty(await DatabaseFixture.QueryAsync(database.Migrator,
            "SELECT nspname::text FROM pg_namespace WHERE nspname IN ('identity', 'reference')"));
    }

    [Fact]
    public async Task ApiIsAliveButNotHealthyWithoutTheDatabase()
    {
        var unavailable = new NpgsqlConnectionStringBuilder(server.App) { Port = 1, Timeout = 1 }.ConnectionString;
        await using var factory = CreateFactory(unavailable);
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, await StatusAsync(client, "/alive"));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, await StatusAsync(client, "/health"));
    }

    private static WebApplicationFactory<WebApi::Program> CreateFactory(string connectionString) =>
        new WebApplicationFactory<WebApi::Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:businessdb", connectionString));

    private static async Task<HttpStatusCode> StatusAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), CancellationToken);
        return response.StatusCode;
    }
}
