namespace ParkingShenanigans.Tests;

public interface ICleanupCollection : IDbFixture
{
    Task CleanupCollectionAsync(CancellationToken cancellationToken = default);
}
