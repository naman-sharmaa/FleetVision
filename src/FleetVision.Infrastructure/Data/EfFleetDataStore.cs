using Microsoft.EntityFrameworkCore;
using FleetVision.Application.Interfaces;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;

namespace FleetVision.Infrastructure.Data;

public class EfFleetDataStore : IFleetDataStore
{
    private readonly IApplicationDbContext _context;

    public EfFleetDataStore(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Vehicle>> GetVehiclesAsync(bool includeDeleted = false, CancellationToken ct = default)
    {
        var query = _context.Vehicles
            .AsNoTracking()
            .Include(v => v.AssignedDrivers).ThenInclude(d => d.User)
            .Include(v => v.SimulatorConfig)
            .AsQueryable();

        if (!includeDeleted)
            query = query.Where(v => !v.IsDeleted);

        return await query.OrderBy(v => v.VehicleNumber).ToListAsync(ct);
    }

    public async Task<Vehicle?> GetVehicleByIdAsync(int id, bool includeDetails = false, CancellationToken ct = default)
    {
        var query = _context.Vehicles
            .AsNoTracking()
            .Include(v => v.AssignedDrivers).ThenInclude(d => d.User)
            .Include(v => v.SimulatorConfig)
            .AsQueryable();

        if (includeDetails)
        {
            query = query
                .Include(v => v.Locations.OrderByDescending(l => l.RecordedAt).Take(20))
                .Include(v => v.Trips.OrderByDescending(t => t.StartedAt).Take(10))
                .Include(v => v.Alerts.OrderByDescending(a => a.CreatedAt).Take(10))
                .Include(v => v.MaintenanceRecords.OrderByDescending(m => m.ServiceDate).Take(10));
        }

        return await query.FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted, ct);
    }

    public async Task<Vehicle?> GetVehicleByNumberAsync(string vehicleNumber, CancellationToken ct = default)
    {
        return await _context.Vehicles
            .Include(v => v.AssignedDrivers).ThenInclude(d => d.User)
            .FirstOrDefaultAsync(v => v.VehicleNumber == vehicleNumber && !v.IsDeleted, ct);
    }

    public async Task<bool> VehicleExistsAsync(string vehicleNumber, string? registrationNumber = null, int? excludeVehicleId = null, CancellationToken ct = default)
    {
        return await _context.Vehicles.AnyAsync(v =>
            (v.VehicleNumber == vehicleNumber || (!string.IsNullOrEmpty(registrationNumber) && v.RegistrationNumber == registrationNumber)) &&
            (!excludeVehicleId.HasValue || v.Id != excludeVehicleId.Value), ct);
    }

    public async Task<Vehicle> CreateVehicleAsync(Vehicle vehicle, int? assignedDriverId = null, int? defaultRouteId = null, CancellationToken ct = default)
    {
        vehicle.CreatedAt = DateTime.UtcNow;
        await _context.Vehicles.AddAsync(vehicle, ct);
        await _context.SaveChangesAsync(ct);

        if (assignedDriverId.HasValue)
        {
            var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.Id == assignedDriverId.Value, ct);
            if (driver != null)
            {
                driver.AssignedVehicleId = vehicle.Id;
                await _context.SaveChangesAsync(ct);
            }
        }

        var firstRoute = await _context.SavedRoutes.AsNoTracking().FirstOrDefaultAsync(ct);
        var sim = new SimulatorConfiguration
        {
            VehicleId = vehicle.Id,
            IsEnabled = true,
            IsRunning = false,
            RouteId = defaultRouteId ?? firstRoute?.Id,
            SimulationSpeedMultiplier = 1.0m,
            UpdateIntervalSeconds = 2.0m,
            LoopRoute = true,
            CreatedAt = DateTime.UtcNow
        };
        await _context.SimulatorConfigurations.AddAsync(sim, ct);
        await _context.SaveChangesAsync(ct);
        return vehicle;
    }

    public async Task<bool> UpdateVehicleAsync(Vehicle vehicle, int? assignedDriverId = null, CancellationToken ct = default)
    {
        var existing = await _context.Vehicles.Include(v => v.AssignedDrivers).FirstOrDefaultAsync(v => v.Id == vehicle.Id && !v.IsDeleted, ct);
        if (existing == null) return false;

        existing.VehicleName = vehicle.VehicleName;
        existing.VehicleType = vehicle.VehicleType;
        existing.Model = vehicle.Model;
        existing.Manufacturer = vehicle.Manufacturer;
        existing.FuelType = vehicle.FuelType;
        existing.FuelCapacity = vehicle.FuelCapacity;
        existing.CurrentFuelLevel = vehicle.CurrentFuelLevel;
        existing.MaximumSpeed = vehicle.MaximumSpeed;
        existing.HealthStatus = vehicle.HealthStatus;
        existing.MaintenanceDueDate = vehicle.MaintenanceDueDate;
        existing.UpdatedAt = DateTime.UtcNow;

        var currentDriver = existing.AssignedDrivers.FirstOrDefault();
        if (currentDriver?.Id != assignedDriverId)
        {
            if (currentDriver != null) currentDriver.AssignedVehicleId = null;
            if (assignedDriverId.HasValue)
            {
                var newDriver = await _context.Drivers.FirstOrDefaultAsync(d => d.Id == assignedDriverId.Value, ct);
                if (newDriver != null) newDriver.AssignedVehicleId = existing.Id;
            }
        }

        await _context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> SoftDeleteVehicleAsync(int id, CancellationToken ct = default)
    {
        var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted, ct);
        if (vehicle == null) return false;

        vehicle.IsDeleted = true;
        vehicle.Status = VehicleStatus.Offline;
        vehicle.UpdatedAt = DateTime.UtcNow;

        var sim = await _context.SimulatorConfigurations.FirstOrDefaultAsync(s => s.VehicleId == id, ct);
        if (sim != null) sim.IsRunning = false;

        await _context.SaveChangesAsync(ct);
        return true;
    }

    public async Task UpdateVehicleTelemetryAsync(Vehicle vehicle, CancellationToken ct = default)
    {
        var existing = await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicle.Id, ct);
        if (existing != null)
        {
            existing.LastLatitude = vehicle.LastLatitude;
            existing.LastLongitude = vehicle.LastLongitude;
            existing.LastKnownSpeed = vehicle.LastKnownSpeed;
            existing.LastHeading = vehicle.LastHeading;
            existing.LastTelemetryAt = vehicle.LastTelemetryAt;
            existing.Status = vehicle.Status;
            existing.CurrentFuelLevel = vehicle.CurrentFuelLevel;
            await _context.SaveChangesAsync(ct);
        }
    }

    public async Task<List<Driver>> GetDriversAsync(CancellationToken ct = default)
    {
        return await _context.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.AssignedVehicle)
            .OrderBy(d => d.User != null ? d.User.FullName : "")
            .ToListAsync(ct);
    }

    public async Task<Driver?> GetDriverByIdAsync(int id, CancellationToken ct = default)
    {
        return await _context.Drivers
            .Include(d => d.User)
            .Include(d => d.AssignedVehicle)
            .FirstOrDefaultAsync(d => d.Id == id, ct);
    }

    public async Task<Driver?> GetDriverByUserIdAsync(string userId, CancellationToken ct = default)
    {
        return await _context.Drivers
            .Include(d => d.User)
            .Include(d => d.AssignedVehicle)
            .FirstOrDefaultAsync(d => d.UserId == userId, ct);
    }

    public async Task<List<Driver>> GetUnassignedOrAssignedDriversAsync(int? vehicleId = null, CancellationToken ct = default)
    {
        return await _context.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .Where(d => d.AssignedVehicleId == null || (vehicleId.HasValue && d.AssignedVehicleId == vehicleId.Value))
            .ToListAsync(ct);
    }

    public async Task<bool> DriverLicenseExistsAsync(string licenseNumber, int? excludeDriverId = null, CancellationToken ct = default)
    {
        return await _context.Drivers.AnyAsync(d => d.LicenseNumber == licenseNumber && (!excludeDriverId.HasValue || d.Id != excludeDriverId.Value), ct);
    }

    public async Task<Driver> CreateDriverAsync(Driver driver, CancellationToken ct = default)
    {
        driver.CreatedAt = DateTime.UtcNow;
        await _context.Drivers.AddAsync(driver, ct);
        await _context.SaveChangesAsync(ct);
        return driver;
    }

    public async Task<bool> UpdateDriverAsync(Driver driver, CancellationToken ct = default)
    {
        var existing = await _context.Drivers.FirstOrDefaultAsync(d => d.Id == driver.Id, ct);
        if (existing == null) return false;

        existing.PhoneNumber = driver.PhoneNumber;
        existing.LicenseNumber = driver.LicenseNumber;
        existing.LicenseExpiry = driver.LicenseExpiry;
        existing.EmploymentStatus = driver.EmploymentStatus;
        existing.AssignedVehicleId = driver.AssignedVehicleId;
        await _context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteDriverAsync(int id, CancellationToken ct = default)
    {
        var existing = await _context.Drivers.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (existing == null) return false;

        _context.Drivers.Remove(existing);
        await _context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<List<SavedRoute>> GetSavedRoutesAsync(CancellationToken ct = default)
        => await _context.SavedRoutes.AsNoTracking().ToListAsync(ct);

    public async Task<List<SimulatorConfiguration>> GetSimulatorConfigsAsync(CancellationToken ct = default)
        => await _context.SimulatorConfigurations
            .Include(s => s.Vehicle)
            .Include(s => s.Route)
            .Where(s => s.Vehicle != null && !s.Vehicle.IsDeleted)
            .ToListAsync(ct);

    public async Task UpdateSimulatorRunningAsync(int? vehicleId, bool isRunning, CancellationToken ct = default)
    {
        var query = _context.SimulatorConfigurations.AsQueryable();
        if (vehicleId.HasValue) query = query.Where(s => s.VehicleId == vehicleId.Value);
        var list = await query.ToListAsync(ct);
        foreach (var cfg in list) cfg.IsRunning = isRunning;
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateSimulatorCoordinateIndexAsync(int vehicleId, int coordinateIndex, CancellationToken ct = default)
    {
        var cfg = await _context.SimulatorConfigurations.FirstOrDefaultAsync(s => s.VehicleId == vehicleId, ct);
        if (cfg != null)
        {
            cfg.CurrentCoordinateIndex = coordinateIndex;
            await _context.SaveChangesAsync(ct);
        }
    }

    public async Task<List<Geofence>> GetGeofencesAsync(bool activeOnly = false, CancellationToken ct = default)
    {
        var q = _context.Geofences.AsNoTracking().AsQueryable();
        if (activeOnly) q = q.Where(g => g.IsActive);
        return await q.OrderByDescending(g => g.CreatedAt).ToListAsync(ct);
    }

    public async Task<Geofence?> GetGeofenceByIdAsync(int id, CancellationToken ct = default)
        => await _context.Geofences.FirstOrDefaultAsync(g => g.Id == id, ct);

    public async Task<Geofence> CreateGeofenceAsync(Geofence geofence, CancellationToken ct = default)
    {
        await _context.Geofences.AddAsync(geofence, ct);
        await _context.SaveChangesAsync(ct);
        return geofence;
    }

    public async Task<bool> UpdateGeofenceAsync(Geofence geofence, CancellationToken ct = default)
    {
        var existing = await _context.Geofences.FirstOrDefaultAsync(g => g.Id == geofence.Id, ct);
        if (existing == null) return false;
        existing.Name = geofence.Name;
        existing.Description = geofence.Description;
        existing.ShapeType = geofence.ShapeType;
        existing.GeofenceType = geofence.GeofenceType;
        existing.CenterLatitude = geofence.CenterLatitude;
        existing.CenterLongitude = geofence.CenterLongitude;
        existing.Radius = geofence.Radius;
        existing.PolygonCoordinates = geofence.PolygonCoordinates;
        existing.IsActive = geofence.IsActive;
        await _context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteGeofenceAsync(int id, CancellationToken ct = default)
    {
        var existing = await _context.Geofences.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (existing == null) return false;
        _context.Geofences.Remove(existing);
        await _context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<List<Alert>> GetAlertsAsync(string? severity = null, int? vehicleId = null, bool unackOnly = false, int limit = 100, CancellationToken ct = default)
    {
        var query = _context.Alerts.AsNoTracking().Include(a => a.Vehicle).AsQueryable();
        if (vehicleId.HasValue) query = query.Where(a => a.VehicleId == vehicleId.Value);
        if (!string.IsNullOrWhiteSpace(severity) && Enum.TryParse<AlertSeverity>(severity, true, out var sev))
            query = query.Where(a => a.Severity == sev);
        if (unackOnly) query = query.Where(a => !a.IsAcknowledged);

        return await query.OrderByDescending(a => a.CreatedAt).Take(limit).ToListAsync(ct);
    }

    public async Task<int> GetActiveAlertsCountAsync(CancellationToken ct = default)
        => await _context.Alerts.AsNoTracking().CountAsync(a => !a.IsAcknowledged, ct);

    public async Task<bool> HasUnacknowledgedAlertAsync(int vehicleId, AlertType alertType, string? titlePrefix = null, CancellationToken ct = default)
    {
        var list = await _context.Alerts.AsNoTracking()
            .Where(a => a.VehicleId == vehicleId && a.AlertType == alertType && !a.IsAcknowledged)
            .ToListAsync(ct);

        if (string.IsNullOrWhiteSpace(titlePrefix)) return list.Count > 0;
        return list.Any(a => a.Title.StartsWith(titlePrefix, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<Alert> CreateAlertAsync(Alert alert, CancellationToken ct = default)
    {
        await _context.Alerts.AddAsync(alert, ct);
        await _context.SaveChangesAsync(ct);
        return alert;
    }

    public async Task<bool> AcknowledgeAlertAsync(long id, string acknowledgedBy, CancellationToken ct = default)
    {
        var alert = await _context.Alerts.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (alert == null) return false;
        alert.IsAcknowledged = true;
        alert.AcknowledgedBy = acknowledgedBy;
        alert.AcknowledgedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<int> AcknowledgeAllAlertsAsync(string acknowledgedBy, CancellationToken ct = default)
    {
        var unack = await _context.Alerts.Where(a => !a.IsAcknowledged).ToListAsync(ct);
        foreach (var a in unack)
        {
            a.IsAcknowledged = true;
            a.AcknowledgedBy = acknowledgedBy;
            a.AcknowledgedAt = DateTime.UtcNow;
        }
        await _context.SaveChangesAsync(ct);
        return unack.Count;
    }

    public async Task<List<Trip>> GetTripsAsync(int? vehicleId = null, int limit = 100, CancellationToken ct = default)
    {
        var q = _context.Trips
            .AsNoTracking()
            .Include(t => t.Vehicle)
            .Include(t => t.Driver)!.ThenInclude(d => d!.User)
            .AsQueryable();

        if (vehicleId.HasValue) q = q.Where(t => t.VehicleId == vehicleId.Value);
        return await q.OrderByDescending(t => t.StartedAt).Take(limit).ToListAsync(ct);
    }

    public async Task<Trip?> GetTripByIdAsync(long id, CancellationToken ct = default)
    {
        return await _context.Trips
            .AsNoTracking()
            .Include(t => t.Vehicle)
            .Include(t => t.Driver)!.ThenInclude(d => d!.User)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task<Trip?> GetActiveTripForVehicleAsync(int vehicleId, CancellationToken ct = default)
        => await _context.Trips.FirstOrDefaultAsync(t => t.VehicleId == vehicleId && t.TripStatus == TripStatus.InProgress, ct);

    public async Task<Trip> CreateTripAsync(Trip trip, CancellationToken ct = default)
    {
        await _context.Trips.AddAsync(trip, ct);
        await _context.SaveChangesAsync(ct);
        return trip;
    }

    public async Task UpdateTripAsync(Trip trip, CancellationToken ct = default)
    {
        var existing = await _context.Trips.FirstOrDefaultAsync(t => t.Id == trip.Id, ct);
        if (existing != null)
        {
            existing.EndLatitude = trip.EndLatitude;
            existing.EndLongitude = trip.EndLongitude;
            existing.TotalDistance = trip.TotalDistance;
            existing.AverageSpeed = trip.AverageSpeed;
            existing.MaximumSpeed = trip.MaximumSpeed;
            existing.FuelConsumed = trip.FuelConsumed;
            existing.TripStatus = trip.TripStatus;
            existing.EndedAt = trip.EndedAt;
            await _context.SaveChangesAsync(ct);
        }
    }

    public async Task AddVehicleLocationAsync(VehicleLocation location, CancellationToken ct = default)
    {
        await _context.VehicleLocations.AddAsync(location, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<List<VehicleLocation>> GetVehicleLocationsAsync(int vehicleId, DateTime? from = null, DateTime? to = null, int limit = 100, CancellationToken ct = default)
    {
        var q = _context.VehicleLocations.AsNoTracking().Where(l => l.VehicleId == vehicleId);
        if (from.HasValue) q = q.Where(l => l.RecordedAt >= from.Value);
        if (to.HasValue) q = q.Where(l => l.RecordedAt <= to.Value);

        var list = await q.OrderByDescending(l => l.RecordedAt).Take(limit).ToListAsync(ct);
        list.Reverse();
        return list;
    }

    public async Task<VehicleLocation?> GetLatestVehicleLocationAsync(int vehicleId, CancellationToken ct = default)
        => await _context.VehicleLocations.AsNoTracking().Where(l => l.VehicleId == vehicleId).OrderByDescending(l => l.RecordedAt).FirstOrDefaultAsync(ct);

    public async Task<List<MaintenanceRecord>> GetMaintenanceRecordsAsync(int? vehicleId = null, CancellationToken ct = default)
    {
        var q = _context.MaintenanceRecords.AsNoTracking().Include(m => m.Vehicle).AsQueryable();
        if (vehicleId.HasValue) q = q.Where(m => m.VehicleId == vehicleId.Value);
        return await q.OrderByDescending(m => m.ServiceDate).ToListAsync(ct);
    }

    public async Task<MaintenanceRecord> CreateMaintenanceRecordAsync(MaintenanceRecord record, CancellationToken ct = default)
    {
        await _context.MaintenanceRecords.AddAsync(record, ct);
        var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == record.VehicleId, ct);
        if (vehicle != null)
        {
            if (record.NextServiceDate.HasValue) vehicle.MaintenanceDueDate = record.NextServiceDate;
            vehicle.HealthStatus = record.Status == MaintenanceStatus.Completed ? "Good" : "Needs Service";
        }
        await _context.SaveChangesAsync(ct);
        return record;
    }

    public Task<bool> AnySavedRoutesAsync(CancellationToken ct = default) => _context.SavedRoutes.AnyAsync(ct);
    public Task<bool> AnyVehiclesAsync(CancellationToken ct = default) => _context.Vehicles.AnyAsync(ct);
    public Task<bool> AnyDriversAsync(CancellationToken ct = default) => _context.Drivers.AnyAsync(ct);
    public Task<bool> AnySimulatorConfigsAsync(CancellationToken ct = default) => _context.SimulatorConfigurations.AnyAsync(ct);
    public Task<bool> AnyGeofencesAsync(CancellationToken ct = default) => _context.Geofences.AnyAsync(ct);
    public Task<bool> AnyTripsAsync(CancellationToken ct = default) => _context.Trips.AnyAsync(ct);
    public Task<bool> AnyAlertsAsync(CancellationToken ct = default) => _context.Alerts.AnyAsync(ct);
    public Task<bool> AnyMaintenanceRecordsAsync(CancellationToken ct = default) => _context.MaintenanceRecords.AnyAsync(ct);

    public async Task SeedSavedRoutesAsync(IEnumerable<SavedRoute> routes, CancellationToken ct = default)
    {
        await _context.SavedRoutes.AddRangeAsync(routes, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task SeedVehiclesAsync(IEnumerable<Vehicle> vehicles, CancellationToken ct = default)
    {
        await _context.Vehicles.AddRangeAsync(vehicles, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task SeedDriversAsync(IEnumerable<Driver> drivers, CancellationToken ct = default)
    {
        await _context.Drivers.AddRangeAsync(drivers, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task SeedSimulatorConfigsAsync(IEnumerable<SimulatorConfiguration> configs, CancellationToken ct = default)
    {
        await _context.SimulatorConfigurations.AddRangeAsync(configs, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task SeedGeofencesAsync(IEnumerable<Geofence> geofences, CancellationToken ct = default)
    {
        await _context.Geofences.AddRangeAsync(geofences, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task SeedVehicleLocationsAsync(IEnumerable<VehicleLocation> locations, CancellationToken ct = default)
    {
        await _context.VehicleLocations.AddRangeAsync(locations, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task SeedAlertsAsync(IEnumerable<Alert> alerts, CancellationToken ct = default)
    {
        await _context.Alerts.AddRangeAsync(alerts, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task SeedMaintenanceRecordsAsync(IEnumerable<MaintenanceRecord> records, CancellationToken ct = default)
    {
        await _context.MaintenanceRecords.AddRangeAsync(records, ct);
        await _context.SaveChangesAsync(ct);
    }
}
