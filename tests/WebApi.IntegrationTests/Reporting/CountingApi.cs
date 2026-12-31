using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Operations;
using Origin.Modules.Reporting;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Reporting;

/// <summary>An API instance whose endpoints count what a visitor does.</summary>
internal sealed class CountingApi : IAsyncDisposable
{
    public const string Browser =
        "Mozilla/5.0 (iPhone; CPU iPhone OS 18_5 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.5 Mobile/15E148 Safari/604.1";

    private readonly ApiTestHost _host;

    private CountingApi(ApiTestHost host) => _host = host;

    public IServiceProvider Services => _host.Services;

    public string Logs => string.Join('\n', _host.Logs.Select(entry => $"{entry.Message} {entry.Exception}"));

    public static async Task<CountingApi> StartAsync(
        string connectionString, TimeProvider? time = null, Action<WebApplicationBuilder>? configure = null) =>
        new(await ApiTestHost.StartAsync(connectionString, "Production", TestContext.Current.CancellationToken, builder =>
        {
            builder.Configuration.AddInMemoryCollection(
            [
                new(RecoverySettings.HoldKey, "off"), new(RecoverySettings.PeriodKey, "period-1"),
                new(RecoverySettings.EnvironmentKey, "test")
            ]);
            // It logs addresses, and those of the reference endpoints hold the consumer.
            builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
            builder.Services.AddSingleton(time ?? TimeProvider.System);
            new OperationsModule().Register(builder);
            new ReportingModule().Register(builder);
            configure?.Invoke(builder);
        }));

    /// <summary>
    /// For example <c>click?productId=…</c>. The visitor always gets the same answer, whether it was counted or not.
    /// </summary>
    public async Task VisitAsync(Guid brandId, string fact, string? userAgent = Browser, (string Name, string Value)? header = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/reference/marketing/{brandId}/{fact}");
        if (userAgent is not null)
            Assert.True(request.Headers.TryAddWithoutValidation("User-Agent", userAgent));
        if (header is { } extra)
            request.Headers.Add(extra.Name, extra.Value);
        using var response = await _host.Client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    /// <summary>A normal shutdown, which saves what is left.</summary>
    public Task StopAsync() => _host.Services.GetRequiredService<IHost>().StopAsync(TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
