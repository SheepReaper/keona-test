using Aspire.Hosting;

namespace ParkingShenanigans.Tests;

public interface IDbFixture : IAsyncLifetime
{
    DistributedApplication App { get; }
}
