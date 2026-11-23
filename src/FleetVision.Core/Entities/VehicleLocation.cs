using System.ComponentModel.DataAnnotations;

namespace FleetVision.Core.Entities;

public class VehicleLocation
{
    public long Id { get; set; }

    public int VehicleId { get; set; }
    public virtual Vehicle? Vehicle { get; set; }

    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }

    public decimal Speed { get; set; } // km/h
    public decimal Heading { get; set; } // 0-360 degrees
    public decimal Altitude { get; set; } // meters
    public decimal Accuracy { get; set; } // meters

    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

    [MaxLength(50)]
    public string Source { get; set; } = "Simulator"; // Simulator, Device, Manual

    public bool IgnitionOn { get; set; } = true;
}
