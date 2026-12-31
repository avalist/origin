using Microsoft.Extensions.DependencyInjection;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Outbox;

namespace Origin.WebApi.IntegrationTests.Reporting;

/// <summary>TF-16: which consumers engaged with which brands in a month, until the worker closes that month.</summary>
public sealed class EngagementPairTests(DatabaseFixture database) : OutboxTest(database), IAsyncLifetime
{
    private readonly Guid _brand = Guid.NewGuid();
    private readonly Guid _other = Guid.NewGuid();
    private readonly Guid _product = Guid.NewGuid();
    private readonly Guid _consumer = Guid.NewGuid();

    /// <summary>February of next year. The month before it is always in the future, also on the last day of a year.</summary>
    private readonly DateOnly _february = new(DateTime.UtcNow.Year + 1, 2, 1);

    private readonly TestClock _clock = new();
    private AdminApi _admin = null!;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _admin = new AdminApi(Database.App);
        await (await _admin.SignedInAsync(await _admin.EnrolledAsync())).ApproveAsync("visitor_events");
        // One second before midnight in Bangkok, which is 7 hours ahead of UTC.
        _clock.Advance(new DateTimeOffset(_february.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7)).AddSeconds(-1) - _clock.GetUtcNow());
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _admin.DisposeAsync();
        await DisposeAsync();
    }

    [Fact]
    public async Task AConsumerIsOnePairPerBrandAndMonth()
    {
        await using var api = await CountingApi.StartAsync(Database.App, _clock);

        await api.VisitAsync(_brand, "click");
        await api.VisitAsync(_brand, $"view?consumerId={_consumer}");
        Assert.Empty(await PairsAsync());

        await api.VisitAsync(_brand, $"favorite?productId={_product}&consumerId={_consumer}");
        await api.VisitAsync(_brand, $"follow?consumerId={_consumer}");
        await api.VisitAsync(_brand, $"click?consumerId={_consumer}");
        await api.VisitAsync(_brand, $"click?productId={_product}&consumerId={_consumer}");
        Assert.Equal(["january brand 1"], await PairsAsync());

        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => api.VisitAsync(_other, $"click?consumerId={_consumer}")));
        Assert.Equal(["january brand 1", "january other 1"], await PairsAsync());

        _clock.Advance(TimeSpan.FromSeconds(1));
        await api.VisitAsync(_brand, $"click?consumerId={_consumer}");
        await api.StopAsync();

        Assert.Equal(["february brand 1", "january brand 1", "january other 1"], await PairsAsync());
        Assert.Equal("20", await ScalarAsync($"SELECT sum(count)::text FROM reporting.daily_counts WHERE brand_id = '{_other}'"));
    }

    [Fact]
    public async Task AClosedMonthKeepsOnlyTheNumberOfPairs()
    {
        const string marker = "Marker/7";
        await using var api = await CountingApi.StartAsync(Database.App, _clock);
        var userAgent = $"{CountingApi.Browser} {marker}";
        await api.VisitAsync(_brand, $"follow?consumerId={_consumer}", userAgent);
        foreach (var consumer in (Guid[])[_consumer, Guid.NewGuid(), Guid.NewGuid()])
            await api.VisitAsync(_other, $"click?consumerId={consumer}", userAgent);
        _clock.Advance(TimeSpan.FromSeconds(1));
        var later = Guid.NewGuid();
        await api.VisitAsync(_brand, $"click?consumerId={later}", userAgent);
        await api.StopAsync();

        // January closes at the start of 3 March, or of 2 March in a leap year.
        var due = DateTime.IsLeapYear(_february.Year) ? "03-02" : "03-03";
        Assert.Equal(
            [$"{{\"month\": \"{_february.Year}-01-01\"}} {_february.Year}-{due} 00:00:00", $"{{\"month\": \"{_february.Year}-02-01\"}} {_february.Year}-03-31 00:00:00"],
            await QueryAsync("""
                SELECT concat_ws(' ', payload - 'aggregateId' - 'aggregateVersion', next_attempt_at AT TIME ZONE 'Asia/Bangkok')
                FROM reporting.outbox_messages WHERE type = 'reporting.month_due.v1' ORDER BY next_attempt_at
                """));

        _clock.Advance(TimeSpan.FromDays(30));
        await DeliverJanuaryAsync();

        Assert.Equal(["brand 1", "other 3"], await FinalAsync());
        Assert.Equal(["february brand 1"], await PairsAsync());
        Assert.Equal(["february open", "january closed"], await QueryAsync(
            "SELECT trim(to_char(month, 'month')) || CASE WHEN closed_at IS NULL THEN ' open' ELSE ' closed' END FROM reporting.months ORDER BY 1"));
        var closedAt = await ClosedAtAsync();

        // As if the worker had stopped before it recorded that the event was handled.
        await ExecuteAsync("DELETE FROM reporting.handler_receipts; UPDATE reporting.outbox_messages SET processed_at = NULL WHERE processed_at IS NOT NULL");
        await DeliverJanuaryAsync();

        Assert.Equal(["brand 1", "other 3"], await FinalAsync());
        Assert.Equal(["february brand 1"], await PairsAsync());
        Assert.Equal(closedAt, await ClosedAtAsync());
        Assert.Equal("1", await ScalarAsync("SELECT count(*)::text FROM reporting.outbox_messages WHERE processed_at IS NULL AND attempts = 0"));

        Assert.Empty(await TablesWithAsync(_consumer.ToString("N")));
        Assert.Equal(["reporting.pairs"], await TablesWithAsync(later.ToString("N")));
        Assert.Empty(await TablesWithAsync(marker));
        foreach (var secret in (string[])[_consumer.ToString(), later.ToString(), marker])
            Assert.DoesNotContain(secret, api.Logs, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AMonthReplayedTooEarlyStaysOpenUntilItIsDue()
    {
        await using var api = await CountingApi.StartAsync(Database.App, _clock);
        await api.VisitAsync(_brand, $"follow?consumerId={_consumer}");

        await DeliverJanuaryAsync();

        Assert.Empty(await FinalAsync());
        await api.VisitAsync(_brand, $"follow?consumerId={Guid.NewGuid()}");
        await api.StopAsync();
        Assert.Equal(["january brand 2"], await PairsAsync());
        var due = DateTime.IsLeapYear(_february.Year) ? "03-02" : "03-03";
        Assert.Equal($"{_february.Year}-{due} 00:00:00", await ScalarAsync(
            "SELECT (next_attempt_at AT TIME ZONE 'Asia/Bangkok')::text FROM reporting.outbox_messages WHERE processed_at IS NULL"));

        _clock.Advance(TimeSpan.FromDays(30) + TimeSpan.FromSeconds(1));
        await DeliverJanuaryAsync();

        Assert.Equal(["brand 2"], await FinalAsync());
        Assert.Empty(await PairsAsync());
    }

    /// <summary>Delivers the event of January now, as an operator's replay does, to a worker with the clock of the test.</summary>
    private async Task DeliverJanuaryAsync()
    {
        await ExecuteAsync($"UPDATE reporting.outbox_messages SET next_attempt_at = now() WHERE processed_at IS NULL AND payload->>'month' = '{_february.Year}-01-01'");
        await using var worker = BuildWorker(configure: builder => builder.Services.AddSingleton<TimeProvider>(_clock));
        await worker.StartAsync(CancellationToken);
        await UntilAsync("SELECT 'done' WHERE NOT EXISTS (SELECT 1 FROM reporting.outbox_messages WHERE processed_at IS NULL AND (attempts > 0 OR next_attempt_at <= now()))");
        await worker.StopAsync(CancellationToken);
    }

    private Task<IReadOnlyList<string>> PairsAsync() => QueryAsync($"""
        SELECT concat_ws(' ', trim(to_char(month, 'month')), {Name("brand_id")}, count(*)) FROM reporting.pairs GROUP BY month, brand_id ORDER BY 1
        """);

    private Task<IReadOnlyList<string>> FinalAsync() =>
        QueryAsync($"SELECT concat_ws(' ', {Name("brand_id")}, pairs) FROM reporting.final_months ORDER BY 1");

    private Task<string> ClosedAtAsync() => ScalarAsync("SELECT closed_at::text FROM reporting.months WHERE closed_at IS NOT NULL");

    private string Name(string column) => $"CASE {column} WHEN '{_brand}' THEN 'brand' WHEN '{_other}' THEN 'other' END";

    /// <summary>Every table of every module with a row that contains the text, with or without the hyphens of an ID.</summary>
    private Task<IReadOnlyList<string>> TablesWithAsync(string text) => DatabaseFixture.QueryAsync(Database.Migrator, $"""
        SELECT schemaname || '.' || tablename FROM pg_tables
        WHERE schemaname NOT IN ('pg_catalog', 'information_schema') AND (xpath('/row/found/text()', query_to_xml(format(
            'SELECT count(*) AS found FROM %I.%I AS item WHERE replace(item::text, ''-'', '''') ILIKE ''%%{text}%%''',
            schemaname, tablename), false, true, '')))[1]::text::int > 0
        """);
}
