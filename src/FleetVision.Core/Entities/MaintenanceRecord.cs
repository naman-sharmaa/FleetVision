using System.ComponentModel.DataAnnotations;
using FleetVision.Core.Enums;

namespace FleetVision.Core.Entities;

public class MaintenanceRecord
{
    public int Id { get; set; }

    public int VehicleId { get; set; }
    public virtual Vehicle? Vehicle { get; set; }

    [Required]
    [MaxLength(100)]
    public string MaintenanceType { get; set; } = string.Empty; // Oil Change, Brake Inspection, Tire Rotation, Engine Overhaul

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public decimal Cost { get; set; } = 0.0m;

    public DateTime ServiceDate { get; set; } = DateTime.UtcNow;
    public DateTime? NextServiceDate { get; set; }

    public decimal OdometerReading { get; set; } = 0.0m; // km

    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Completed;
}
