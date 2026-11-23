using System.ComponentModel.DataAnnotations;
using FleetVision.Core.Enums;

namespace FleetVision.Core.Entities;

public class Geofence
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(255)]
    public string Description { get; set; } = string.Empty;

    public GeofenceShapeType ShapeType { get; set; } = GeofenceShapeType.Circle;
    public GeofenceType GeofenceType { get; set; } = GeofenceType.PermittedZone;

    public decimal CenterLatitude { get; set; }
    public decimal CenterLongitude { get; set; }
    public decimal Radius { get; set; } = 500.0m; // in meters

    public string? PolygonCoordinates { get; set; } // JSON: [[lat, lng], [lat, lng], ...]

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
