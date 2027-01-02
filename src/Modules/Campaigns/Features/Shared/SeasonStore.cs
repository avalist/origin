using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.Shared;

/// <summary>
/// What every change of a season shares. None of them asks whether campaigns are allowed, so that seasons can be prepared
/// before.
/// </summary>
internal sealed class SeasonStore(CampaignsDbContext context, IActorContext actor, TimeProvider time)
{
    public async Task<Result<SeasonResponse>> ChangeAsync(
        Guid id, string action, Func<CountedSeason, DateTimeOffset, Result> change, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.LockSeasonAsync(id, cancellationToken) is not { } season)
            return SeasonError.Unknown();
        var now = time.GetUtcNow();
        var before = SeasonFacts.Of(season);
        var counted = await context.CountAsync(season, cancellationToken);
        var changed = change(counted, now);
        if (changed.IsFailure)
            return Result<SeasonResponse>.Failure(changed.Errors);
        Audit(action, season, before, SeasonFacts.Of(season));
        if (!await TrySaveAsync(cancellationToken))
            return SeasonError.Overlap();
        await transaction.CommitAsync(cancellationToken);
        return SeasonResponse.From(counted, now);
    }

    public async Task<Result<SeasonResponse>> CreateAsync(SeasonContent content, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var created = Season.Create(content, now);
        if (!created.TryGetValue(out var season))
            return Result<SeasonResponse>.Failure(created.Errors);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        context.Add(season);
        Audit("season.created", season, null, SeasonFacts.Of(season));
        if (!await TrySaveAsync(cancellationToken))
            return SeasonError.Overlap();
        await transaction.CommitAsync(cancellationToken);
        return SeasonResponse.From(new CountedSeason(season, 0, 0), now);
    }

    public async Task<Result> DeleteAsync(Guid id, int version, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.LockSeasonAsync(id, cancellationToken) is not { } season)
            return SeasonError.Unknown();
        if (season.CheckDelete(version) is { } refusal)
            return refusal;
        context.Remove(season);
        Audit("season.deleted", season, SeasonFacts.Of(season), null);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }

    /// <summary>
    /// Returns false if another season has one of the days. Seasons are saved one after the other: two that take the same
    /// days at once would otherwise wait for each other.
    /// </summary>
    private async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        await context.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended('campaigns.seasons', 0))", cancellationToken);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ExclusionViolation, ConstraintName: CampaignsDbContext.SeasonDays })
        {
            return false;
        }
    }

    /// <summary>Never records the name or the text.</summary>
    private void Audit(string action, Season season, SeasonFacts? before, SeasonFacts? after) =>
        context.AppendAudit(new AuditEntry(action, new AuditActor("operator", actor.AccountId!.Value.ToString()),
            new AuditTarget("season", season.Id.ToString()), AuditOutcome.Success)
        {
            Changes = new AuditChanges("status", "firstDay", "lastDay", "lastRequestDay", "productLimit")
                .Add("status", before?.Status, after?.Status)
                .Add("firstDay", Write(before?.FirstDay), Write(after?.FirstDay))
                .Add("lastDay", Write(before?.LastDay), Write(after?.LastDay))
                .Add("lastRequestDay", Write(before?.LastRequestDay), Write(after?.LastRequestDay))
                .Add("productLimit", Write(before?.ProductLimit), Write(after?.ProductLimit))
        }, time);

    private static string? Write(DateOnly? day) => day?.ToString("O", CultureInfo.InvariantCulture);

    private static string? Write(int? number) => number?.ToString(CultureInfo.InvariantCulture);

    private sealed record SeasonFacts(
        string Status, DateOnly FirstDay, DateOnly LastDay, DateOnly LastRequestDay, int ProductLimit)
    {
        public static SeasonFacts Of(Season season) =>
            new(season.Status, season.FirstDay, season.LastDay, season.LastRequestDay, season.ProductLimit);
    }
}
