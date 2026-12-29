using Xunit.v3;

[assembly: Parallelization(MaxThreads = 4)]

namespace Origin.WebApi.IntegrationTests.Common;

/// <summary>
/// Test classes run in parallel, because each test has its own database. A class joins one of these collections if it
/// shares something else.
/// </summary>
internal static class Collections
{
    /// <summary>
    /// Runs workers. PostgreSQL limits their login to 20 connections on the whole server, so these run one at a time,
    /// beside the other classes.
    /// </summary>
    public const string Worker = "Worker";

    /// <summary>
    /// Changes the whole server or process, or captures telemetry, which includes that of every other test in the
    /// process. These run alone.
    /// </summary>
    public const string Exclusive = "Exclusive";
}

[CollectionDefinition(Collections.Exclusive, DisableParallelization = true)]
public sealed class ExclusiveTests;
