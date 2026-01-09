using System.Linq.Expressions;
using MongoDB.Driver;

namespace ParkingShenanigans.ApiService;

public class ParkingDb(IMongoDatabase db)
{
    private IMongoCollection<ParkingInfo> Collection => db.GetCollection<ParkingInfo>("parking");
    private static Expression<Func<ParkingInfo, bool>> IdFilter(string id) => p => p.Id == id;
    private static UpdateDefinition<ParkingInfo> UpdateDef(ParkingInfo parkingInfo) => Builders<ParkingInfo>.Update
        .Set(p => p.DefaultHourlyRate, parkingInfo.DefaultHourlyRate)
        .Set(p => p.GracePeriod, parkingInfo.GracePeriod)
        .Set(p => p.Windows, parkingInfo.Windows);

    public Task SetParkingInfo(ParkingInfo parkingInfo, CancellationToken cancellationToken = default)
    {
        return Collection.UpdateOneAsync(
            IdFilter(parkingInfo.Id),
            UpdateDef(parkingInfo),
            new UpdateOptions { IsUpsert = true },
            cancellationToken);
    }

    public async Task<ParkingInfo?> GetParkingInfo(string id, CancellationToken cancellationToken = default)
    {
        var result = await Collection
            .Find(IdFilter(id))
            .FirstOrDefaultAsync(cancellationToken);

        return result;
    }

    // Update existing parking info, return null if not found
    public async Task<ParkingInfo?> UpdateParkingInfo(ParkingInfo parkingInfo, CancellationToken cancellationToken = default)
    {
        var result = await Collection.FindOneAndUpdateAsync(
            IdFilter(parkingInfo.Id),
            UpdateDef(parkingInfo),
            new FindOneAndUpdateOptions<ParkingInfo>
            {
                ReturnDocument = ReturnDocument.After
            },
            cancellationToken);

        return result;
    }

    // Create new parking info, return null if already exists
    public async Task<ParkingInfo?> CreateParkingInfo(ParkingInfo parkingInfo, CancellationToken cancellationToken = default)
    {
        try
        {
            await Collection.InsertOneAsync(parkingInfo, null, cancellationToken);

            return parkingInfo;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return null;
        }
    }
}
