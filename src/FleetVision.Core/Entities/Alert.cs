using System.ComponentModel.DataAnnotations;
using FleetVision.Core.Enums;

namespace FleetVision.Core.Entities;

public class Alert
{
    public long Id { get; set; }

    public int VehicleId { get; set; }
    public virtual Vehicle? Vehicle { get; set; }

    public AlertType AlertType { get; set; }
    public AlertSeverity Severity { get; set; } = AlertSeverity.Medium;

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsAcknowledged { get; set; } = false;

    [MaxLength(100)]
    public string? AcknowledgedBy { get; set; }

    public DateTime? AcknowledgedAt { get; set; }
}
