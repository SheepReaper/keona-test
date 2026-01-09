using Microsoft.Extensions.Logging;

using Aspire.Hosting;

using MongoDB.Driver;

[assembly: AssemblyFixture(typeof(ParkingShenanigans.Tests.DbFixture))]
namespace ParkingShenanigans.Tests;
public sealed class DbFixture : IDbFixture
{
    private bool _disposed = false;
    DistributedApplication? _app = null;
    MongoClient? _mongoClient = null;
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);
    private const string DatabaseName = "parkingDbTest";

    public DistributedApplication App => _app ?? throw new InvalidOperationException("App not initialized.");

    public IMongoDatabase Database => _mongoClient?.GetDatabase(DatabaseName) ?? throw new InvalidOperationException("MongoClient not initialized.");
    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.ParkingShenanigans_AppHost>(
            args: ["--integration-test"],
            cancellationToken);

        appHost.Services.AddLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Debug);
            // Override the logging filters from the app's configuration
            logging.AddFilter(appHost.Environment.ApplicationName, LogLevel.Debug);
            logging.AddFilter("Aspire.", LogLevel.Debug);
            // To output logs to the xUnit.net ITestOutputHelper, consider adding a package from https://www.nuget.org/packages?q=xunit+logging
        });

        appHost.Services.ConfigureHttpClientDefaults(clientBuilder =>
        {
            // clientBuilder.AddStandardResilienceHandler();
        });

        _app = await appHost.BuildAsync(cancellationToken).WaitAsync(DefaultTimeout, cancellationToken);

        await _app.StartAsync(cancellationToken).WaitAsync(DefaultTimeout, cancellationToken);

        await _app.ResourceNotifications.WaitForResourceHealthyAsync(DatabaseName, cancellationToken).WaitAsync(DefaultTimeout, cancellationToken);

        var mongoCon = await _app.GetConnectionStringAsync(DatabaseName, cancellationToken);

        _mongoClient = new MongoClient(mongoCon);

        await _mongoClient.DropDatabaseAsync(DatabaseName, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        if (_mongoClient is not null)
        {
            await _mongoClient.DropDatabaseAsync(DatabaseName);

            _mongoClient.Dispose();
            _mongoClient = null;
        }

        if (_app is not null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();

            _app = null;
        }

        _disposed = true;
    }

    public Task DropCollectionAsync(string collectionName, CancellationToken cancellationToken = default)
    {
        return Database.DropCollectionAsync(collectionName, cancellationToken);
    }
}
