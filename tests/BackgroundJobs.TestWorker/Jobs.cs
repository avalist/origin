using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Stages;
using Activity = Origin.BuildingBlocks.Stages.Activity;

namespace Origin.BackgroundJobs.TestWorker;

internal enum JobKind
{
    Normal,
    Fail,
    FailInDatabase,
    FailForGood,
    Hang,
    Crash,
    CrashOnce,
    CallOutside,
    CallOutsideAndCrashOnce,
    NeedVisitorEvents,

    /// <summary>Waits until tests release <see cref="JobHandler.TestLock"/>.</summary>
    Wait,
    WaitThenFail,
    WaitThenCallOutside
}

internal sealed record JobRequested(Guid AggregateId, JobKind Kind, int WorkMs = 0) : IIntegrationEvent
{
    public static string EventType => "jobs.requested.v1";

    public int AggregateVersion => 1;
}

/// <summary>Has two handlers. The second fails or crashes for its first attempts.</summary>
internal sealed record JobSplit(Guid AggregateId, int BadAttempts, bool Crash) : IIntegrationEvent
{
    public static string EventType => "jobs.split.v1";

    public int AggregateVersion => 1;
}

internal sealed record JobVersioned(Guid AggregateId, int AggregateVersion) : IIntegrationEvent
{
    public static string EventType => "jobs.versioned.v1";
}

/// <summary>No handler is registered, like an event from a newer API.</summary>
internal sealed record JobUnknown(Guid AggregateId) : IIntegrationEvent
{
    public static string EventType => "jobs.unknown.v1";

    public int AggregateVersion => 1;
}

internal sealed class JobHandler(JobsDbContext context, IActivityGate gate, IConfiguration configuration)
    : IEventHandler<JobRequested>
{
    public const long TestLock = 4242;
    public const string Marker = "marker-secret-7d1f";

    public async Task HandleAsync(JobRequested integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        await Task.Delay(integrationEvent.WorkMs, cancellationToken);
        switch (integrationEvent.Kind)
        {
            case JobKind.Fail:
                throw new InvalidOperationException(Marker);
            case JobKind.FailInDatabase:
                await context.Database.ExecuteSqlAsync($"SELECT {Marker}::int", cancellationToken);
                break;
            case JobKind.FailForGood:
                throw new EventFailedException("refused", permanent: true);
            case JobKind.Hang:
                await Task.Delay(Timeout.Infinite, cancellationToken);
                break;
            case JobKind.Crash:
            case JobKind.CrashOnce when delivery.Attempt == 1:
                Crash.Now();
                break;
            case JobKind.NeedVisitorEvents:
                if ((await gate.CheckAsync(Activity.VisitorEvents, brandId: null, cancellationToken)).IsFailure)
                    throw new EventFailedException("activity_unavailable");
                break;
            case JobKind.Wait or JobKind.WaitThenFail or JobKind.WaitThenCallOutside:
                await WaitForTestAsync(cancellationToken);
                break;
            case JobKind.Normal or JobKind.CrashOnce or JobKind.CallOutside or JobKind.CallOutsideAndCrashOnce:
            default:
                break;
        }

        if (integrationEvent.Kind == JobKind.WaitThenFail)
            throw new InvalidOperationException(Marker);

        if (integrationEvent.Kind is JobKind.CallOutside or JobKind.CallOutsideAndCrashOnce or JobKind.WaitThenCallOutside)
        {
            await delivery.EnsureLeaseAsync(cancellationToken);
            context.Add(new ExternalCall { EventId = delivery.EventId });
            await context.SaveChangesAsync(cancellationToken);
            if (integrationEvent.Kind == JobKind.CallOutsideAndCrashOnce && delivery.Attempt == 1)
                Crash.Now();
        }

        context.Add(new Effect { EventId = delivery.EventId, Handler = "job" });
    }

    // Shared, so that two workers waiting for it continue at the same moment.
    private async Task WaitForTestAsync(CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(configuration.GetRequiredConnectionString(ModuleDatabase.ConnectionName));
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"SELECT pg_advisory_lock_shared({TestLock}), pg_advisory_unlock_shared({TestLock})", connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

internal sealed class FirstHandler(JobsDbContext context) : IEventHandler<JobSplit>
{
    public Task HandleAsync(JobSplit integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        context.Add(new Effect { EventId = delivery.EventId, Handler = "first" });
        return Task.CompletedTask;
    }
}

internal sealed class SecondHandler(JobsDbContext context) : IEventHandler<JobSplit>
{
    public Task HandleAsync(JobSplit integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        // Not saved when this attempt fails.
        context.Add(new Effect { EventId = delivery.EventId, Handler = "second" });
        if (delivery.Attempt <= integrationEvent.BadAttempts)
        {
            if (integrationEvent.Crash)
                Crash.Now();
            throw new InvalidOperationException(JobHandler.Marker);
        }

        return Task.CompletedTask;
    }
}

/// <summary>Keeps the newest version, whatever order the events arrive in.</summary>
internal sealed class VersionHandler(JobsDbContext context) : IEventHandler<JobVersioned>
{
    public async Task HandleAsync(JobVersioned integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        var latest = await context.Latest.SingleOrDefaultAsync(row => row.Id == integrationEvent.AggregateId, cancellationToken);
        if (latest is null)
            context.Add(new Latest { Id = integrationEvent.AggregateId, Version = integrationEvent.AggregateVersion });
        else if (latest.Version < integrationEvent.AggregateVersion)
            latest.Version = integrationEvent.AggregateVersion;
    }
}

internal static class Crash
{
    /// <summary>Ends the process at once, as a lost server would.</summary>
    public static void Now()
    {
        Process.GetCurrentProcess().Kill();
        Thread.Sleep(Timeout.Infinite);
    }
}
