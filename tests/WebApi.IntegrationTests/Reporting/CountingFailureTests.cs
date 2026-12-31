using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Origin.Modules.Reporting.Infrastructure.Persistence;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;

namespace Origin.WebApi.IntegrationTests.Reporting;

/// <summary>TF-16: a visitor never notices that counting failed, but a metric shows it.</summary>
[Collection(Collections.Exclusive)]
public sealed class CountingFailureTests(DatabaseFixture database) : DatabaseTest(database), IAsyncLifetime
{
    private readonly Guid _brand = Guid.NewGuid();
    private readonly Guid _consumer = Guid.NewGuid();
    private AdminApi _admin = null!;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _admin = new AdminApi(Database.App);
        await (await _admin.SignedInAsync(await _admin.EnrolledAsync())).ApproveAsync("visitor_events");
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _admin.DisposeAsync();
        await DisposeAsync();
    }

    [Theory]
    [InlineData("reporting.pairs", "pair", 2)]
    [InlineData("operations.stage_states", "gate", 1)]
    public async Task AVisitorWaitsAboutASecondAtMost(string locked, string step, int clicks)
    {
        await using var api = await CountingApi.StartAsync(Database.App);
        using var failures = new Failures(api);
        // The first call takes longer, because it prepares the database access.
        await api.VisitAsync(_brand, $"click?consumerId={Guid.NewGuid()}");

        await using (var connection = new NpgsqlConnection(Database.App))
        {
            await connection.OpenAsync(CancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(CancellationToken);
            await using var command = new NpgsqlCommand($"LOCK TABLE {locked} IN ACCESS EXCLUSIVE MODE", connection, transaction);
            await command.ExecuteNonQueryAsync(CancellationToken);

            var elapsed = Stopwatch.StartNew();
            await api.VisitAsync(_brand, $"click?consumerId={_consumer}");
            Assert.InRange(elapsed.Elapsed, TimeSpan.FromSeconds(0.9), TimeSpan.FromSeconds(3));
        }

        await api.StopAsync();
        Assert.Equal([$"step={step} 1"], failures.Seen);
        Assert.Equal([$"{clicks} 1"], await DatabaseFixture.QueryAsync(Database.App, """
            SELECT concat_ws(' ', (SELECT sum(count) FROM reporting.daily_counts), (SELECT count(*) FROM reporting.pairs))
            """));
        Assert.DoesNotContain(_consumer.ToString(), api.Logs, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CountsThatCannotBeSavedAtShutdownAreReportedAsLost()
    {
        await using var api = await CountingApi.StartAsync(Database.App, configure: builder =>
            builder.Services.ConfigureDbContext<ReportingDbContext>(options => options.AddInterceptors(new NoCommits())));
        using var failures = new Failures(api);

        await api.VisitAsync(_brand, "view");
        await api.VisitAsync(_brand, "view");
        await api.StopAsync();

        Assert.Contains("step=save 1", failures.Seen);
        Assert.Equal("step=lost 2", failures.Seen.Last());
    }

    private sealed class NoCommits : DbTransactionInterceptor
    {
        public override ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction, TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default) =>
            throw new TimeoutException("Synthetic failure");
    }

    /// <summary>What the failure metric of one API instance measured, with every label.</summary>
    private sealed class Failures : IDisposable
    {
        private readonly MeterListener _listener = new();
        private readonly ConcurrentQueue<string> _seen = new();

        public Failures(CountingApi api)
        {
            var factory = api.Services.GetRequiredService<IMeterFactory>();
            _listener.InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Name == "origin.marketing.failures" && ReferenceEquals(instrument.Meter.Scope, factory))
                    listener.EnableMeasurementEvents(instrument);
            };
            _listener.SetMeasurementEventCallback<long>((_, count, labels, _) =>
                _seen.Enqueue(string.Join(' ', labels.ToArray().Select(label => $"{label.Key}={label.Value}").Append($"{count}"))));
            _listener.Start();
        }

        public IEnumerable<string> Seen => _seen;

        public void Dispose() => _listener.Dispose();
    }
}
