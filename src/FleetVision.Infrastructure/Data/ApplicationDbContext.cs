using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using FleetVision.Application.Interfaces;
using FleetVision.Core.Entities;

namespace FleetVision.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<VehicleLocation> VehicleLocations => Set<VehicleLocation>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<Geofence> Geofences => Set<Geofence>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
    public DbSet<SimulatorConfiguration> SimulatorConfigurations => Set<SimulatorConfiguration>();
    public DbSet<SavedRoute> SavedRoutes => Set<SavedRoute>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Vehicle Configuration
        builder.Entity<Vehicle>(b =>
        {
            b.HasKey(v => v.Id);
            b.HasIndex(v => v.VehicleNumber).IsUnique();
            b.HasIndex(v => v.RegistrationNumber).IsUnique();

            b.Property(v => v.LastLatitude).HasPrecision(18, 6);
            b.Property(v => v.LastLongitude).HasPrecision(18, 6);
            b.Property(v => v.LastKnownSpeed).HasPrecision(10, 2);
            b.Property(v => v.LastHeading).HasPrecision(10, 2);
            b.Property(v => v.FuelCapacity).HasPrecision(10, 2);
            b.Property(v => v.CurrentFuelLevel).HasPrecision(10, 2);
            b.Property(v => v.MaximumSpeed).HasPrecision(10, 2);

            b.HasOne(v => v.SimulatorConfig)
             .WithOne(s => s.Vehicle)
             .HasForeignKey<SimulatorConfiguration>(s => s.VehicleId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // Driver Configuration
        builder.Entity<Driver>(b =>
        {
            b.HasKey(d => d.Id);
            b.HasIndex(d => d.LicenseNumber).IsUnique();
            b.HasIndex(d => d.UserId);

            b.HasOne(d => d.User)
             .WithOne(u => u.DriverProfile)
             .HasForeignKey<Driver>(d => d.UserId)
             .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(d => d.AssignedVehicle)
             .WithMany(v => v.AssignedDrivers)
             .HasForeignKey(d => d.AssignedVehicleId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // VehicleLocation Configuration
        builder.Entity<VehicleLocation>(b =>
        {
            b.HasKey(l => l.Id);
            b.HasIndex(l => new { l.VehicleId, l.RecordedAt });

            b.Property(l => l.Latitude).HasPrecision(18, 6);
            b.Property(l => l.Longitude).HasPrecision(18, 6);
            b.Property(l => l.Speed).HasPrecision(10, 2);
            b.Property(l => l.Heading).HasPrecision(10, 2);
            b.Property(l => l.Altitude).HasPrecision(10, 2);
            b.Property(l => l.Accuracy).HasPrecision(10, 2);

            b.HasOne(l => l.Vehicle)
             .WithMany(v => v.Locations)
             .HasForeignKey(l => l.VehicleId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // Trip Configuration
        builder.Entity<Trip>(b =>
        {
            b.HasKey(t => t.Id);
            b.HasIndex(t => new { t.VehicleId, t.StartedAt });

            b.Property(t => t.StartLatitude).HasPrecision(18, 6);
            b.Property(t => t.StartLongitude).HasPrecision(18, 6);
            b.Property(t => t.EndLatitude).HasPrecision(18, 6);
            b.Property(t => t.EndLongitude).HasPrecision(18, 6);
            b.Property(t => t.TotalDistance).HasPrecision(10, 2);
            b.Property(t => t.AverageSpeed).HasPrecision(10, 2);
            b.Property(t => t.MaximumSpeed).HasPrecision(10, 2);
            b.Property(t => t.FuelConsumed).HasPrecision(10, 2);

            b.HasOne(t => t.Vehicle)
             .WithMany(v => v.Trips)
             .HasForeignKey(t => t.VehicleId)
             .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(t => t.Driver)
             .WithMany(d => d.Trips)
             .HasForeignKey(t => t.DriverId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // Geofence Configuration
        builder.Entity<Geofence>(b =>
        {
            b.HasKey(g => g.Id);
            b.Property(g => g.CenterLatitude).HasPrecision(18, 6);
            b.Property(g => g.CenterLongitude).HasPrecision(18, 6);
            b.Property(g => g.Radius).HasPrecision(10, 2);
        });

        // Alert Configuration
        builder.Entity<Alert>(b =>
        {
            b.HasKey(a => a.Id);
            b.HasIndex(a => new { a.VehicleId, a.CreatedAt });
            b.HasIndex(a => a.IsAcknowledged);

            b.Property(a => a.Latitude).HasPrecision(18, 6);
            b.Property(a => a.Longitude).HasPrecision(18, 6);

            b.HasOne(a => a.Vehicle)
             .WithMany(v => v.Alerts)
             .HasForeignKey(a => a.VehicleId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // Maintenance Record Configuration
        builder.Entity<MaintenanceRecord>(b =>
        {
            b.HasKey(m => m.Id);
            b.Property(m => m.Cost).HasPrecision(10, 2);
            b.Property(m => m.OdometerReading).HasPrecision(10, 2);

            b.HasOne(m => m.Vehicle)
             .WithMany(v => v.MaintenanceRecords)
             .HasForeignKey(m => m.VehicleId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // Saved Route Configuration
        builder.Entity<SavedRoute>(b =>
        {
            b.HasKey(r => r.Id);
            b.Property(r => r.TotalDistance).HasPrecision(10, 2);
            b.Property(r => r.EstimatedDuration).HasPrecision(10, 2);
        });

        // Simulator Configuration
        builder.Entity<SimulatorConfiguration>(b =>
        {
            b.HasKey(s => s.Id);
            b.Property(s => s.SimulationSpeedMultiplier).HasPrecision(10, 2);
            b.Property(s => s.UpdateIntervalSeconds).HasPrecision(10, 2);

            b.HasOne(s => s.Route)
             .WithMany(r => r.SimulatorConfigurations)
             .HasForeignKey(s => s.RouteId)
             .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
