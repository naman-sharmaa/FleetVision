using System.ComponentModel.DataAnnotations;
using FleetVision.Core.Enums;

namespace FleetVision.Core.Entities;

public class Vehicle
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string VehicleNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string VehicleName { get; set; } = string.Empty;

    public VehicleType VehicleType { get; set; } = VehicleType.DeliveryVan;

    [MaxLength(100)]
    public string Model { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Manufacturer { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string RegistrationNumber { get; set; } = string.Empty;

    public FuelType FuelType { get; set; } = FuelType.Diesel;

    public decimal FuelCapacity { get; set; } = 60.0m; // Liters
    public decimal CurrentFuelLevel { get; set; } = 45.0m; // Liters
    public decimal MaximumSpeed { get; set; } = 90.0m; // km/h

    public VehicleStatus Status { get; set; } = VehicleStatus.Offline;

    public decimal? LastLatitude { get; set; }
    public decimal? LastLongitude { get; set; }
    public decimal? LastKnownSpeed { get; set; }
    public decimal? LastHeading { get; set; }
    public DateTime? LastTelemetryAt { get; set; }

    [MaxLength(50)]
    public string HealthStatus { get; set; } = "Good"; // Good, Warning, Needs Service

    public DateTime? MaintenanceDueDate { get; set; }
    public bool IsDeleted { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public virtual ICollection<Driver> AssignedDrivers { get; set; } = new List<Driver>();
    public virtual ICollection<VehicleLocation> Locations { get; set; } = new List<VehicleLocation>();
    public virtual ICollection<Trip> Trips { get; set; } = new List<Trip>();
    public virtual ICollection<Alert> Alerts { get; set; } = new List<Alert>();
    public virtual ICollection<MaintenanceRecord> MaintenanceRecords { get; set; } = new List<MaintenanceRecord>();
    public virtual SimulatorConfiguration? SimulatorConfig { get; set; }
}
