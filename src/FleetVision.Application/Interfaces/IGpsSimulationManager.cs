using FleetVision.Core.DTOs;

namespace FleetVision.Application.Interfaces;

public class ActiveSimulationVehicle
{
    public int VehicleId { get; set; }
    public string VehicleNumber { get; set; } = string.Empty;
    public string VehicleName { get; set; } = string.Empty;
    public bool IsRunning { get; set; }
    public decimal SpeedMultiplier { get; set; } = 1.0m;
    public int RouteId { get; set; }
    public string RouteName { get; set; } = string.Empty;
    public List<RoutePoint> RouteCoordinates { get; set; } = new();
    public int CurrentIndex { get; set; } = 0;
    public double SegmentProgress { get; set; } = 0.0;
    public decimal CurrentSpeed { get; set; } = 45m;
    public decimal TargetSpeed { get; set; } = 55m;
    public decimal MaximumSpeed { get; set; } = 90m;
    public decimal CurrentHeading { get; set; } = 0m;
    public bool LoopRoute { get; set; } = true;
    public int IdleStopRemainingTicks { get; set; } = 0;
}

public interface IGpsSimulationManager
{
    Task InitializeFromDatabaseAsync(CancellationToken cancellationToken = default);
    Task<SimulatorStatusDto> GetStatusAsync();
    Task<bool> StartVehicleSimulationAsync(int vehicleId);
    Task<bool> PauseVehicleSimulationAsync(int vehicleId);
    Task<bool> ResumeVehicleSimulationAsync(int vehicleId);
    Task<bool> StopVehicleSimulationAsync(int vehicleId);
    Task StartAllAsync();
    Task StopAllAsync();
    Task SetSpeedMultiplierAsync(int? vehicleId, decimal multiplier);
    IReadOnlyCollection<ActiveSimulationVehicle> GetActiveVehicles();
}
