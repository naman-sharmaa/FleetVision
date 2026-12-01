using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using FleetVision.Core.Entities;

namespace FleetVision.Infrastructure.Mongo;

public static class MongoMappingConfig
{
    private static int _initialized = 0;

    public static void Register()
    {
        if (Interlocked.Exchange(ref _initialized, 1) == 1)
            return;

        try
        {
            BsonSerializer.RegisterSerializer(new DecimalSerializer(BsonType.Decimal128));
            BsonSerializer.RegisterSerializer(new NullableSerializer<decimal>(new DecimalSerializer(BsonType.Decimal128)));
        }
        catch
        {
            // Serializer may already be registered
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(Vehicle)))
        {
            BsonClassMap.RegisterClassMap<Vehicle>(cm =>
            {
                cm.AutoMap();
                cm.SetIgnoreExtraElements(true);
                cm.MapIdMember(v => v.Id);
                cm.UnmapMember(v => v.AssignedDrivers);
                cm.UnmapMember(v => v.Locations);
                cm.UnmapMember(v => v.Trips);
                cm.UnmapMember(v => v.Alerts);
                cm.UnmapMember(v => v.MaintenanceRecords);
                cm.UnmapMember(v => v.SimulatorConfig);
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(Driver)))
        {
            BsonClassMap.RegisterClassMap<Driver>(cm =>
            {
                cm.AutoMap();
                cm.SetIgnoreExtraElements(true);
                cm.MapIdMember(d => d.Id);
                cm.UnmapMember(d => d.User);
                cm.UnmapMember(d => d.AssignedVehicle);
                cm.UnmapMember(d => d.Trips);
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(VehicleLocation)))
        {
            BsonClassMap.RegisterClassMap<VehicleLocation>(cm =>
            {
                cm.AutoMap();
                cm.SetIgnoreExtraElements(true);
                cm.MapIdMember(l => l.Id);
                cm.UnmapMember(l => l.Vehicle);
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(Trip)))
        {
            BsonClassMap.RegisterClassMap<Trip>(cm =>
            {
                cm.AutoMap();
                cm.SetIgnoreExtraElements(true);
                cm.MapIdMember(t => t.Id);
                cm.UnmapMember(t => t.Vehicle);
                cm.UnmapMember(t => t.Driver);
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(Geofence)))
        {
            BsonClassMap.RegisterClassMap<Geofence>(cm =>
            {
                cm.AutoMap();
                cm.SetIgnoreExtraElements(true);
                cm.MapIdMember(g => g.Id);
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(Alert)))
        {
            BsonClassMap.RegisterClassMap<Alert>(cm =>
            {
                cm.AutoMap();
                cm.SetIgnoreExtraElements(true);
                cm.MapIdMember(a => a.Id);
                cm.UnmapMember(a => a.Vehicle);
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(MaintenanceRecord)))
        {
            BsonClassMap.RegisterClassMap<MaintenanceRecord>(cm =>
            {
                cm.AutoMap();
                cm.SetIgnoreExtraElements(true);
                cm.MapIdMember(m => m.Id);
                cm.UnmapMember(m => m.Vehicle);
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(SavedRoute)))
        {
            BsonClassMap.RegisterClassMap<SavedRoute>(cm =>
            {
                cm.AutoMap();
                cm.SetIgnoreExtraElements(true);
                cm.MapIdMember(r => r.Id);
                cm.UnmapMember(r => r.SimulatorConfigurations);
            });
        }

        if (!BsonClassMap.IsClassMapRegistered(typeof(SimulatorConfiguration)))
        {
            BsonClassMap.RegisterClassMap<SimulatorConfiguration>(cm =>
            {
                cm.AutoMap();
                cm.SetIgnoreExtraElements(true);
                cm.MapIdMember(s => s.Id);
                cm.UnmapMember(s => s.Vehicle);
                cm.UnmapMember(s => s.Route);
            });
        }
    }
}
