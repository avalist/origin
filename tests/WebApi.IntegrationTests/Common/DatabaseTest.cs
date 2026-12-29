namespace Origin.WebApi.IntegrationTests.Common;

/// <summary>
/// Each test has a migrated database to itself while it runs, so test classes can run in parallel. Only its rows are
/// removed afterwards, so a test must not change the schema or permissions that another test uses.
/// </summary>
public abstract class DatabaseTest(DatabaseFixture server) : IAsyncLifetime
{
    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    protected TestDatabase Database { get; private set; } = null!;

    public async ValueTask InitializeAsync() => Database = await server.RentAsync();

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        // Null if it could not be created.
        if (Database is not null)
            await server.ReturnAsync(Database);
    }
}
