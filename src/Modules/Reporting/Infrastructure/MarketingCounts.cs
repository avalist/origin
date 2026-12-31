using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Marketing;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Reporting.Domain;

namespace Origin.Modules.Reporting.Infrastructure;

internal sealed partial class MarketingCounts(
    IHttpContextAccessor accessor, IActivityGate gate, PendingCounts counts, PairSaver pairs, MarketingMetrics metrics,
    TimeProvider time, ILogger<MarketingCounts> logger) : IMarketingCounts
{
    /// <summary>The longest that counting may hold up the visitor.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(1);

    public Task ViewedAsync(Guid brandId, Guid? productId, Guid? consumerId) =>
        CountAsync(FactType.View, brandId, productId, consumerId);

    public Task ClickedOutAsync(Guid brandId, Guid? productId, Guid? consumerId) =>
        CountAsync(FactType.OutboundClick, brandId, productId, consumerId);

    public Task FavoritedAsync(Guid brandId, Guid productId, Guid consumerId) =>
        CountAsync(FactType.FavoriteAdded, brandId, productId, consumerId);

    public Task FollowedAsync(Guid brandId, Guid consumerId) =>
        CountAsync(FactType.FollowAdded, brandId, productId: null, consumerId);

    private async Task CountAsync(string type, Guid brandId, Guid? productId, Guid? consumerId)
    {
        var isCounted = false;
        try
        {
            if (accessor.HttpContext is not { } visit || !VisitorHeaders.ShowAPerson(visit.Request.Headers))
                return;

            using var limit = new CancellationTokenSource(Limit);
            if ((await gate.CheckAsync(Activity.VisitorEvents, brandId: null, limit.Token)).IsFailure)
                return;

            // Read once, so that the total and the pair agree at midnight.
            var today = EngagementMonth.DayOf(time.GetUtcNow());
            counts.AddOne(new CountKey(brandId, today, productId ?? Guid.Empty, type, consumerId is not null));
            isCounted = true;

            // Looking is not engaging, and a guest has no identity to pair.
            if (type != FactType.View && consumerId is { } accountId)
                await pairs.SaveAsync(EngagementMonth.MonthOf(today), brandId, accountId, limit.Token);
        }
        catch (Exception exception)
        {
            // The visitor's page or redirect must work anyway. The message can hold IDs, so only the type is logged.
            if (isCounted)
                metrics.PairFailed();
            else
                metrics.GateFailed();
            LogFailed(logger, exception.GetType().FullName);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not fully count a visitor's action: {ExceptionType}")]
    private static partial void LogFailed(ILogger logger, string? exceptionType);
}
