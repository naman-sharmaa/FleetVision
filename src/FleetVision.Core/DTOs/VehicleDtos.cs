using System.ComponentModel.DataAnnotations;
using FleetVision.Core.Enums;

namespace FleetVision.Core.DTOs;

public class VehicleDto
{
    public int Id { get; set; }
    public string VehicleNumber { get; set; } = string.Empty;
    public string VehicleName { get; set; } = string.Empty;
    public VehicleType VehicleType { get; set; }
    public string VehicleTypeName => VehicleType.ToString();
    public string Model { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public FuelType FuelType { get; set; }
    public string FuelTypeName => FuelType.ToString();
    public decimal FuelCapacity { get; set; }
    public decimal CurrentFuelLevel { get; set; }
    public decimal MaximumSpeed { get; set; }
    public VehicleStatus Status { get; set; }
    public string StatusName => Status.ToString();
    public decimal? LastLatitude { get; set; }
    public decimal? LastLongitude { get; set; }
    public decimal? LastKnownSpeed { get; set; }
    public decimal? LastHeading { get; set; }
    public DateTime? LastTelemetryAt { get; set; }
    public string HealthStatus { get; set; } = "Good";
    public DateTime? MaintenanceDueDate { get; set; }
    public string? AssignedDriverName { get; set; }
    public int? AssignedDriverId { get; set; }
    public bool IsSimulationRunning { get; set; }
}

public class CreateVehicleDto
{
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
    public decimal FuelCapacity { get; set; } = 60m;
    public decimal MaximumSpeed { get; set; } = 90m;
    public int? AssignedDriverId { get; set; }
    public int? DefaultRouteId { get; set; }
}

public class UpdateVehicleDto
{
    [Required]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string VehicleName { get; set; } = string.Empty;

    public VehicleType VehicleType { get; set; }
    public string Model { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public FuelType FuelType { get; set; }
    public decimal FuelCapacity { get; set; }
    public decimal CurrentFuelLevel { get; set; }
    public decimal MaximumSpeed { get; set; }
    public string HealthStatus { get; set; } = "Good";
    public DateTime? MaintenanceDueDate { get; set; }
    public int? AssignedDriverId { get; set; }
}

public class TripDto
{
    public long Id { get; set; }
    public int VehicleId { get; set; }
    public string VehicleNumber { get; set; } = string.Empty;
    public string VehicleName { get; set; } = string.Empty;
    public int? DriverId { get; set; }
    public string? DriverName { get; set; }
    public decimal StartLatitude { get; set; }
    public decimal StartLongitude { get; set; }
    public decimal? EndLatitude { get; set; }
    public decimal? EndLongitude { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public decimal TotalDistance { get; set; }
    public decimal AverageSpeed { get; set; }
    public decimal MaximumSpeed { get; set; }
    public TripStatus TripStatus { get; set; }
    public decimal FuelConsumed { get; set; }
}

public class GeofenceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public GeofenceShapeType ShapeType { get; set; }
    public GeofenceType GeofenceType { get; set; }
    public decimal CenterLatitude { get; set; }
    public decimal CenterLongitude { get; set; }
    public decimal Radius { get; set; }
    public string? PolygonCoordinates { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AlertDto
{
    public long Id { get; set; }
    public int VehicleId { get; set; }
    public string VehicleNumber { get; set; } = string.Empty;
    public string VehicleName { get; set; } = string.Empty;
    public AlertType AlertType { get; set; }
    public string AlertTypeName => AlertType.ToString();
    public AlertSeverity Severity { get; set; }
    public string SeverityName => Severity.ToString();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsAcknowledged { get; set; }
    public string? AcknowledgedBy { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
}

public class SimulatorStatusDto
{
    public bool AnyRunning { get; set; }
    public int ActiveCount { get; set; }
    public int TotalSimulatedVehicles { get; set; }
    public List<VehicleSimulatorStateDto> Vehicles { get; set; } = new();
}

public class VehicleSimulatorStateDto
{
    public int VehicleId { get; set; }
    public string VehicleNumber { get; set; } = string.Empty;
    public string VehicleName { get; set; } = string.Empty;
    public bool IsRunning { get; set; }
    public decimal SpeedMultiplier { get; set; }
    public decimal CurrentSpeed { get; set; }
    public string RouteName { get; set; } = string.Empty;
    public int RouteProgressPercent { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
}

public class SimulatorControlDto
{
    public int? VehicleId { get; set; }
    public decimal? SpeedMultiplier { get; set; }
    public int? RouteId { get; set; }
    public bool? LoopRoute { get; set; }
}
