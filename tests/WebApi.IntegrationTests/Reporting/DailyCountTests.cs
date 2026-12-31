using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Origin.Modules.Reporting.Infrastructure.Persistence;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;

namespace Origin.WebApi.IntegrationTests.Reporting;

/// <summary>TF-16: visits to an API instance become totals per brand, day and product.</summary>
public sealed class DailyCountTests(DatabaseFixture database) : DatabaseTest(database), IAsyncLifetime
{
    private readonly Guid _brand = Guid.NewGuid();
    private AdminApi _admin = null!;
    private AdminBrowser _operator = null!;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _admin = new AdminApi(Database.App);
        _operator = await _admin.SignedInAsync(await _admin.EnrolledAsync());
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _admin.DisposeAsync();
        await DisposeAsync();
    }

    [Fact]
    public async Task EachFactAddsOneToItsOwnTotal()
    {
        await _operator.ApproveAsync("visitor_events");
        var (other, product, consumer) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        // Bangkok is 7 hours ahead of UTC, so its day changes at 17:00 UTC.
        var midnight = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1).AddHours(17), TimeSpan.Zero);
        var clock = new TestClock();
        clock.Advance(midnight.AddSeconds(-1) - clock.GetUtcNow());
        await using var api = await CountingApi.StartAsync(Database.App, clock);

        await api.VisitAsync(_brand, "view");
        await api.VisitAsync(_brand, "view");
        await api.VisitAsync(_brand, $"view?consumerId={consumer}");
        await api.VisitAsync(_brand, $"view?productId={product}");
        await api.VisitAsync(_brand, "click");
        await api.VisitAsync(_brand, $"click?productId={product}&consumerId={consumer}");
        await api.VisitAsync(_brand, $"click?productId={product}&consumerId={consumer}");
        await api.VisitAsync(_brand, $"favorite?productId={product}&consumerId={consumer}");
        await api.VisitAsync(_brand, $"follow?consumerId={consumer}");
        await api.VisitAsync(other, "view");
        clock.Advance(TimeSpan.FromSeconds(1));
        await api.VisitAsync(_brand, "view");
        await api.StopAsync();

        Assert.Equal(
            [
                "brand day-1 none follow_added consumer 1",
                "brand day-1 none outbound_click guest 1",
                "brand day-1 none view consumer 1",
                "brand day-1 none view guest 2",
                "brand day-1 product favorite_added consumer 1",
                "brand day-1 product outbound_click consumer 2",
                "brand day-1 product view guest 1",
                "brand day-2 none view guest 1",
                "other day-1 none view guest 1"
            ],
            (await DatabaseFixture.QueryAsync(Database.App, $"""
                SELECT concat_ws(' ', CASE brand_id WHEN '{_brand}' THEN 'brand' WHEN '{other}' THEN 'other' END,
                    'day-' || day - '{midnight:yyyy-MM-dd}'::date + 1,
                    CASE product_id WHEN '{product}' THEN 'product' WHEN '{Guid.Empty}' THEN 'none' END,
                    type, CASE WHEN signed_in THEN 'consumer' ELSE 'guest' END, count)
                FROM reporting.daily_counts
                """)).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task NothingIsCountedWhileTheStageControlIsOff()
    {
        await using var api = await CountingApi.StartAsync(Database.App);
        await api.VisitAsync(_brand, "view");

        await _operator.ApproveAsync("visitor_events");
        await api.VisitAsync(_brand, "click");
        await _operator.PauseAsync("visitor_events");
        await api.VisitAsync(_brand, "view");
        await _operator.ReopenAsync("visitor_events", version: 2);
        await api.VisitAsync(_brand, "click");
        await api.StopAsync();

        Assert.Equal(["outbound_click 2"], await DatabaseFixture.QueryAsync(
            Database.App, "SELECT concat_ws(' ', type, count) FROM reporting.daily_counts"));
    }

    [Fact]
    public async Task OnlyPeopleAreCounted()
    {
        await _operator.ApproveAsync("visitor_events");
        await using var api = await CountingApi.StartAsync(Database.App);

        await api.VisitAsync(_brand, "view", userAgent: null);
        await api.VisitAsync(_brand, "view", "node");
        await api.VisitAsync(_brand, "view", "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)");
        await api.VisitAsync(_brand, "view", "facebookexternalhit/1.1;line-poker/1.0"); // The preview of a link in a LINE chat.
        await api.VisitAsync(_brand, "view", header: ("Sec-Purpose", "prefetch;prerender"));
        await api.VisitAsync(_brand, "view", header: ("X-Moz", "prefetch"));
        Assert.Equal(0, await TotalAsync());

        await api.VisitAsync(_brand, "view");
        await api.VisitAsync(_brand, "view", $"{CountingApi.Browser} Line/15.9.0"); // LINE's in-app browser.
        await api.StopAsync();

        Assert.Equal(2, await TotalAsync());
    }

    [Fact]
    public async Task TwoInstancesThatSaveTheSameTotalsLoseNothing()
    {
        await _operator.ApproveAsync("visitor_events");
        await using var first = await CountingApi.StartAsync(Database.App);
        await using var second = await CountingApi.StartAsync(Database.App);
        var brands = Enumerable.Range(0, 20).Select(_ => Guid.NewGuid()).ToList();

        // Each instance meets the brands in another order.
        await Task.WhenAll(
            Parallel.ForEachAsync(Enumerable.Range(0, 200), CancellationToken,
                async (visit, _) => await first.VisitAsync(brands[visit % 20], "view")),
            Parallel.ForEachAsync(Enumerable.Range(0, 200), CancellationToken,
                async (visit, _) => await second.VisitAsync(brands[19 - (visit % 20)], "view")));
        await Task.WhenAll(first.StopAsync(), second.StopAsync());

        Assert.Equal(["20 20 20"], await DatabaseFixture.QueryAsync(
            Database.App, "SELECT concat_ws(' ', count(*), min(count), max(count)) FROM reporting.daily_counts"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AFailedSaveIsRepeatedOnlyIfNothingWasSaved(bool afterCommit)
    {
        await _operator.ApproveAsync("visitor_events");
        var failure = new FailingCommit(afterCommit);
        await using var api = await CountingApi.StartAsync(Database.App, configure: builder =>
            builder.Services.ConfigureDbContext<ReportingDbContext>(options => options.AddInterceptors(failure)));
        for (var visit = 0; visit < 3; visit++)
            await api.VisitAsync(_brand, "view");

        await failure.Happened.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken);
        Assert.Equal(afterCommit ? 3 : 0, await TotalAsync());
        await api.VisitAsync(_brand, "view");
        await api.StopAsync();

        Assert.Equal(4, await TotalAsync());
    }

    private async Task<int> TotalAsync() => int.Parse(Assert.Single(await DatabaseFixture.QueryAsync(
        Database.App, "SELECT coalesce(sum(count), 0)::text FROM reporting.daily_counts")), provider: null);

    /// <summary>Breaks the first save, either just before it is committed or just after, when only the answer is lost.</summary>
    private sealed class FailingCommit(bool afterCommit) : DbTransactionInterceptor
    {
        private readonly TaskCompletionSource _happened = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Happened => _happened.Task;

        public override ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction, TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
        {
            if (!afterCommit)
                FailOnce();
            return ValueTask.FromResult(result);
        }

        public override Task TransactionCommittedAsync(
            DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            if (afterCommit)
                FailOnce();
            return Task.CompletedTask;
        }

        private void FailOnce()
        {
            if (_happened.TrySetResult())
                throw new TimeoutException("Synthetic failure");
        }
    }
}
