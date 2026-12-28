using Origin.BuildingBlocks.Persistence;

namespace Origin.BuildingBlocks.Outbox;

/// <summary>The limits of one worker process.</summary>
public sealed class OutboxOptions
{
    public const string Section = "BackgroundJobs";

    /// <summary>The wait before looking again when nothing is due.</summary>
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>Items worked on at once.</summary>
    public int Concurrency { get; set; } = 4;

    /// <summary>The time limit of one handler.</summary>
    public TimeSpan HandlerTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>How long an item stays with a worker that has stopped answering.</summary>
    public TimeSpan Lease { get; set; } = TimeSpan.FromMinutes(2);

    public int MaxAttempts { get; set; } = 8;

    /// <summary>The wait after the first failure. It doubles after each further one.</summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(30);

    public TimeSpan MaxRetryDelay { get; set; } = TimeSpan.FromHours(1);

    /// <summary>Applied to the connection string of <see cref="ModuleDatabase.ConnectionName"/>.</summary>
    public int MaxConnections { get; set; } = 10;

    /// <summary>How long running work may take to finish when the worker stops.</summary>
    public TimeSpan ShutdownGrace { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>How long processed items are kept. Failed and quarantined ones are not deleted.</summary>
    public TimeSpan Retention { get; set; } = TimeSpan.FromDays(7);

    /// <summary>Varied by up to a fifth, so that items which failed together do not all return together.</summary>
    public TimeSpan DelayAfter(int failedAttempts, double random)
    {
        var doubled = RetryDelay * Math.Pow(2, Math.Clamp(failedAttempts - 1, 0, 30));
        var varied = (doubled < MaxRetryDelay ? doubled : MaxRetryDelay) * (0.8 + (0.4 * random));
        return varied < MaxRetryDelay ? varied : MaxRetryDelay;
    }

    /// <summary>Returns the first problem, or null.</summary>
    public string? Problem(int mostHandlersForOneEvent)
    {
        if (PollInterval <= TimeSpan.Zero || HandlerTimeout <= TimeSpan.Zero || RetryDelay <= TimeSpan.Zero
            || MaxRetryDelay < RetryDelay || ShutdownGrace < TimeSpan.Zero || Retention <= TimeSpan.Zero)
            return "Every time must be positive, and the longest retry delay at least the first one.";
        if (Concurrency < 1 || MaxAttempts < 1)
            return "Concurrency and MaxAttempts must be at least 1.";
        // A handler can hold one connection while its lease is checked on another, and the dispatcher needs its own.
        if (MaxConnections < (2 * Concurrency) + 1)
            return "MaxConnections must be at least twice the concurrency plus one.";
        // Otherwise an item could still be running when its lease ends.
        return HandlerTimeout * Math.Max(1, mostHandlersForOneEvent) >= Lease
            ? "The lease must be longer than all handlers of one event may take together."
            : null;
    }
}
