using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using FleetVision.Core.Entities;

namespace FleetVision.Infrastructure.Mongo;

public class MongoCounterDocument
{
    [BsonId]
    public string Id { get; set; } = string.Empty;
    public long Seq { get; set; }
}

public class MongoUserDocument
{
    [BsonId]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserName { get; set; } = string.Empty;
    public string NormalizedUserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public bool EmailConfirmed { get; set; }
    public string? PasswordHash { get; set; }
    public string? SecurityStamp { get; set; }
    public string? PhoneNumber { get; set; }
    public bool PhoneNumberConfirmed { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? ProfileImage { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<string> Roles { get; set; } = new();
}

public class MongoRoleDocument
{
    [BsonId]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
}

public class MongoDbContext
{
    private readonly IMongoDatabase _database;
    private bool _indexesCreated = false;
    private readonly SemaphoreSlim _indexLock = new(1, 1);

    public MongoDbContext(string connectionString, string databaseName)
    {
        MongoMappingConfig.Register();
        var client = new MongoClient(connectionString);
        _database = client.GetDatabase(databaseName);
    }

    public IMongoDatabase Database => _database;
    public IMongoCollection<MongoCounterDocument> Counters => _database.GetCollection<MongoCounterDocument>("counters");
    public IMongoCollection<MongoUserDocument> Users => _database.GetCollection<MongoUserDocument>("users");
    public IMongoCollection<MongoRoleDocument> Roles => _database.GetCollection<MongoRoleDocument>("roles");
    public IMongoCollection<Vehicle> Vehicles => _database.GetCollection<Vehicle>("vehicles");
    public IMongoCollection<Driver> Drivers => _database.GetCollection<Driver>("drivers");
    public IMongoCollection<VehicleLocation> VehicleLocations => _database.GetCollection<VehicleLocation>("vehicle_locations");
    public IMongoCollection<Trip> Trips => _database.GetCollection<Trip>("trips");
    public IMongoCollection<Geofence> Geofences => _database.GetCollection<Geofence>("geofences");
    public IMongoCollection<Alert> Alerts => _database.GetCollection<Alert>("alerts");
    public IMongoCollection<MaintenanceRecord> MaintenanceRecords => _database.GetCollection<MaintenanceRecord>("maintenance_records");
    public IMongoCollection<SavedRoute> SavedRoutes => _database.GetCollection<SavedRoute>("saved_routes");
    public IMongoCollection<SimulatorConfiguration> SimulatorConfigurations => _database.GetCollection<SimulatorConfiguration>("simulator_configurations");

    public async Task EnsureIndexesAsync(CancellationToken ct = default)
    {
        if (_indexesCreated) return;
        await _indexLock.WaitAsync(ct);
        try
        {
            if (_indexesCreated) return;

            await Users.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<MongoUserDocument>(
                    Builders<MongoUserDocument>.IndexKeys.Ascending(u => u.NormalizedEmail),
                    new CreateIndexOptions { Unique = true }),
                new CreateIndexModel<MongoUserDocument>(
                    Builders<MongoUserDocument>.IndexKeys.Ascending(u => u.NormalizedUserName),
                    new CreateIndexOptions { Unique = true })
            }, ct);

            await Roles.Indexes.CreateOneAsync(
                new CreateIndexModel<MongoRoleDocument>(
                    Builders<MongoRoleDocument>.IndexKeys.Ascending(r => r.NormalizedName),
                    new CreateIndexOptions { Unique = true }),
                cancellationToken: ct);

            await Vehicles.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<Vehicle>(
                    Builders<Vehicle>.IndexKeys.Ascending(v => v.VehicleNumber),
                    new CreateIndexOptions { Unique = true }),
                new CreateIndexModel<Vehicle>(
                    Builders<Vehicle>.IndexKeys.Ascending(v => v.RegistrationNumber),
                    new CreateIndexOptions { Unique = true })
            }, ct);

            await Drivers.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<Driver>(
                    Builders<Driver>.IndexKeys.Ascending(d => d.LicenseNumber),
                    new CreateIndexOptions { Unique = true }),
                new CreateIndexModel<Driver>(
                    Builders<Driver>.IndexKeys.Ascending(d => d.UserId))
            }, ct);

            await VehicleLocations.Indexes.CreateOneAsync(
                new CreateIndexModel<VehicleLocation>(
                    Builders<VehicleLocation>.IndexKeys
                        .Ascending(l => l.VehicleId)
                        .Descending(l => l.RecordedAt)),
                cancellationToken: ct);

            await Alerts.Indexes.CreateOneAsync(
                new CreateIndexModel<Alert>(
                    Builders<Alert>.IndexKeys
                        .Ascending(a => a.IsAcknowledged)
                        .Descending(a => a.CreatedAt)),
                cancellationToken: ct);

            await Trips.Indexes.CreateOneAsync(
                new CreateIndexModel<Trip>(
                    Builders<Trip>.IndexKeys
                        .Ascending(t => t.VehicleId)
                        .Descending(t => t.StartedAt)),
                cancellationToken: ct);

            _indexesCreated = true;
        }
        finally
        {
            _indexLock.Release();
        }
    }

    public async Task<long> GetNextLongIdAsync(string sequenceName, CancellationToken ct = default)
    {
        var filter = Builders<MongoCounterDocument>.Filter.Eq(c => c.Id, sequenceName);
        var update = Builders<MongoCounterDocument>.Update.Inc(c => c.Seq, 1L);
        var options = new FindOneAndUpdateOptions<MongoCounterDocument>
        {
            IsUpsert = true,
            ReturnDocument = ReturnDocument.After
        };

        var counter = await Counters.FindOneAndUpdateAsync(filter, update, options, ct);
        return counter.Seq;
    }

    public async Task<int> GetNextIntIdAsync(string sequenceName, CancellationToken ct = default)
    {
        var seq = await GetNextLongIdAsync(sequenceName, ct);
        return checked((int)seq);
    }
}
