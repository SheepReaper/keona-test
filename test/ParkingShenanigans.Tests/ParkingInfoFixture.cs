using Aspire.Hosting;

using MongoDB.Driver;

using ParkingShenanigans.ApiService;


namespace ParkingShenanigans.Tests;

public sealed class ParkingInfoFixture(DbFixture dbFixture) : ICleanupCollection
{
    private bool _disposed = false;
    private const string CollectionName = "parking";
    public IMongoCollection<ParkingInfo> ParkingInfos => dbFixture.Database.GetCollection<ParkingInfo>(CollectionName);

    public DistributedApplication App => dbFixture.App;

    public async Task<ParkingInfo> SetParkingInfoAsync(ParkingInfo parkingInfo, CancellationToken cancellationToken = default)
    {
        var result = await ParkingInfos.ReplaceOneAsync(
            pi => pi.Id == parkingInfo.Id,
            parkingInfo,
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);

        Assert.True(result.IsAcknowledged, "ReplaceOneAsync operation was not acknowledged.");

        return parkingInfo;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        await CleanupCollectionAsync();

        _disposed = true;
    }

    public ValueTask InitializeAsync()
    {
        return ValueTask.CompletedTask;
    }

    public Task CleanupCollectionAsync(CancellationToken cancellationToken = default)
    {
        return dbFixture.DropCollectionAsync(CollectionName, cancellationToken);
    }
}
