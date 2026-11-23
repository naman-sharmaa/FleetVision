using FleetVision.Core.Enums;

namespace FleetVision.Core.DTOs;

public class VehicleTelemetryDto
{
    public int VehicleId { get; set; }
    public string VehicleNumber { get; set; } = string.Empty;
    public string VehicleName { get; set; } = string.Empty;
    public VehicleType VehicleType { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal Speed { get; set; } // km/h
    public decimal Heading { get; set; } // degrees 0-360
    public decimal Altitude { get; set; }
    public decimal Accuracy { get; set; }
    public bool IgnitionOn { get; set; }
    public VehicleStatus Status { get; set; }
    public decimal CurrentFuelLevel { get; set; }
    public decimal FuelCapacity { get; set; }
    public string? DriverName { get; set; }
    public DateTime Timestamp { get; set; }
}

public class IngestTelemetryDto
{
    public string? DeviceId { get; set; }
    public string VehicleNumber { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal Speed { get; set; }
    public decimal Heading { get; set; }
    public decimal Altitude { get; set; } = 250m;
    public decimal Accuracy { get; set; } = 5m;
    public bool IgnitionOn { get; set; } = true;
    public DateTime? Timestamp { get; set; }
}

public class FleetStatsDto
{
    public int TotalVehicles { get; set; }
    public int MovingVehicles { get; set; }
    public int IdleVehicles { get; set; }
    public int OfflineVehicles { get; set; }
    public int ActiveAlerts { get; set; }
    public decimal TotalDistanceTodayKm { get; set; }
    public decimal AverageSpeedKmH { get; set; }
    public decimal TotalFuelConsumedLiters { get; set; }
}
