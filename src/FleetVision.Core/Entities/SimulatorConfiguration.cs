namespace FleetVision.Core.Entities;

public class SimulatorConfiguration
{
    public int Id { get; set; }

    public int VehicleId { get; set; }
    public virtual Vehicle? Vehicle { get; set; }

    public bool IsEnabled { get; set; } = true;
    public bool IsRunning { get; set; } = false;

    public int? RouteId { get; set; }
    public virtual SavedRoute? Route { get; set; }

    public decimal SimulationSpeedMultiplier { get; set; } = 1.0m;
    public decimal UpdateIntervalSeconds { get; set; } = 1.0m;
    public bool LoopRoute { get; set; } = true;

    public int CurrentCoordinateIndex { get; set; } = 0;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
