using FleetVision.Core.Enums;

namespace FleetVision.Core.Entities;

public class Trip
{
    public long Id { get; set; }

    public int VehicleId { get; set; }
    public virtual Vehicle? Vehicle { get; set; }

    public int? DriverId { get; set; }
    public virtual Driver? Driver { get; set; }

    public decimal StartLatitude { get; set; }
    public decimal StartLongitude { get; set; }

    public decimal? EndLatitude { get; set; }
    public decimal? EndLongitude { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }

    public decimal TotalDistance { get; set; } = 0.0m; // km
    public decimal AverageSpeed { get; set; } = 0.0m; // km/h
    public decimal MaximumSpeed { get; set; } = 0.0m; // km/h

    public TripStatus TripStatus { get; set; } = TripStatus.InProgress;

    public decimal FuelConsumed { get; set; } = 0.0m; // Liters
}
