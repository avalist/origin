namespace Origin.WebApi.IntegrationTests.Common;

/// <summary>Database tests share one server, so they run one at a time. Each starts with freshly migrated schemas.</summary>
[Collection("Database")]
public abstract class DatabaseTest(DatabaseFixture database) : IAsyncLifetime
{
    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    protected DatabaseFixture Database { get; } = database;

    public async ValueTask InitializeAsync() => await Database.ResetAsync();

    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }
}
