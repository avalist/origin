extern alias WebApi;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Http;

/// <summary>Checks the real API host. These requests never reach the database.</summary>
public sealed class ApiContractTests(ApiContractTests.Hosts hosts) : IClassFixture<ApiContractTests.Hosts>
{
    private static readonly string[] OutsideTheContract = ["/health", "/alive"];

    [Fact]
    public async Task PlatformStatusExposesOnlyItsNameAndVersion()
    {
        using var client = hosts.Production.CreateClient();

        Assert.Equal("""{"name":"origin","apiVersion":"v1"}""",
            await client.GetStringAsync(new Uri("/api/v1/platform/status", UriKind.Relative), TestContext.Current.CancellationToken));
    }

    [Fact]
    public void EveryBusinessEndpointIsVersioned()
    {
        var routes = hosts.Production.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Select(endpoint => "/" + endpoint.RoutePattern.RawText?.TrimStart('/'))
            .Except(OutsideTheContract).ToList();

        Assert.NotEmpty(routes);
        Assert.All(routes, route => Assert.StartsWith("/api/v1/", route, StringComparison.Ordinal));
    }

    [Fact]
    public async Task UnknownRouteReturnsAProblem()
    {
        using var client = hosts.Production.CreateClient();
        using var response = await client.GetAsync(new Uri("/api/v1/unknown", UriKind.Relative), TestContext.Current.CancellationToken);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("not_found", problem.GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Production", HttpStatusCode.NotFound)]
    public async Task ApiDocumentationIsAvailableOnlyInDevelopment(string environment, HttpStatusCode expected)
    {
        var factory = environment == "Production" ? hosts.Production : hosts.Development;
        using var client = factory.CreateClient();

        foreach (var path in (string[])["/openapi/v1.json", "/swagger/index.html"])
        {
            using var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);
            Assert.Equal(expected, response.StatusCode);
        }
    }

    public sealed class Hosts : IAsyncDisposable
    {
        private readonly TestCertificate _certificate = new();

        public Hosts()
        {
            Production = CreateFactory("Production");
            Development = CreateFactory("Development");
        }

        internal WebApplicationFactory<WebApi::Program> Production { get; }
        internal WebApplicationFactory<WebApi::Program> Development { get; }

        public async ValueTask DisposeAsync()
        {
            await Production.DisposeAsync();
            await Development.DisposeAsync();
            _certificate.Dispose();
        }

        private WebApplicationFactory<WebApi::Program> CreateFactory(string environment) =>
            new WebApplicationFactory<WebApi::Program>().WithWebHostBuilder(builder => builder
                .UseEnvironment(environment)
                .UseSetting("DataProtection:CertificatePath", _certificate.Path)
                .UseSetting("DataProtection:CertificatePassword", _certificate.Password)
                .UseSetting("ConnectionStrings:businessdb", "Host=127.0.0.1;Port=1;Database=unused;Username=unused"));
    }
}
