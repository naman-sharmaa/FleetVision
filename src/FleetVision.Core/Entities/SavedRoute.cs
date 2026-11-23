using System.ComponentModel.DataAnnotations;

namespace FleetVision.Core.Entities;

public class SavedRoute
{
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public string RouteCoordinates { get; set; } = "[]"; // JSON array of [lat, lng] coordinates along real road

    public decimal TotalDistance { get; set; } = 0.0m; // km
    public decimal EstimatedDuration { get; set; } = 0.0m; // minutes

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual ICollection<SimulatorConfiguration> SimulatorConfigurations { get; set; } = new List<SimulatorConfiguration>();
}
