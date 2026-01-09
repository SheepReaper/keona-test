namespace ParkingShenanigans.Tests;

public abstract class ApiTestBase(IDbFixture dbFixture) : IAsyncLifetime
{
    private bool _disposed = false;
    public HttpClient ApiClient { get; } = dbFixture.App.CreateHttpClient("apiservice");

    public virtual async ValueTask InitializeAsync()
    {
        await dbFixture.App.ResourceNotifications
            .WaitForResourceHealthyAsync("apiservice", TestContext.Current.CancellationToken)
            .WaitAsync(DbFixture.DefaultTimeout, TestContext.Current.CancellationToken);

        if(dbFixture is ICleanupCollection cleanupCollection)
        {
            await cleanupCollection.CleanupCollectionAsync(TestContext.Current.CancellationToken);
        }
    }

    public virtual async ValueTask DisposeAsync()
    {
        if (_disposed) return;

        if(dbFixture is ICleanupCollection cleanupCollection)
        {
            await cleanupCollection.CleanupCollectionAsync();
        }

        ApiClient.Dispose();

        _disposed = true;

        GC.SuppressFinalize(this);
    }
}
