namespace Origin.WebApi.IntegrationTests.Common;

/// <summary>Each test gets its own database with every migration applied, so test classes can run in parallel.</summary>
public abstract class DatabaseTest(DatabaseFixture server) : IAsyncLifetime
{
    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    protected TestDatabase Database { get; private set; } = null!;

    public async ValueTask InitializeAsync() => Database = await server.CreateDatabaseAsync();

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        // Null if it could not be created.
        if (Database is not null)
            await Database.DisposeAsync();
    }
}
