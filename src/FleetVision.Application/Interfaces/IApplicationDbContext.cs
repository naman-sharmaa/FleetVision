using Microsoft.EntityFrameworkCore;
using FleetVision.Core.Entities;

namespace FleetVision.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Vehicle> Vehicles { get; }
    DbSet<Driver> Drivers { get; }
    DbSet<VehicleLocation> VehicleLocations { get; }
    DbSet<Trip> Trips { get; }
    DbSet<Geofence> Geofences { get; }
    DbSet<Alert> Alerts { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<MaintenanceRecord> MaintenanceRecords { get; }
    DbSet<SimulatorConfiguration> SimulatorConfigurations { get; }
    DbSet<SavedRoute> SavedRoutes { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
