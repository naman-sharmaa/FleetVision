using System.ComponentModel.DataAnnotations;

namespace FleetVision.Core.Entities;

public class Notification
{
    public long Id { get; set; }

    public string? UserId { get; set; }
    public virtual ApplicationUser? User { get; set; }

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Message { get; set; } = string.Empty;

    [MaxLength(50)]
    public string NotificationType { get; set; } = "General"; // Alert, System, Geofence, Trip

    public bool IsRead { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
