using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using FleetVision.Application.Interfaces;
using FleetVision.Core.DTOs;

namespace FleetVision.Application.Services;

public class GpsSimulationManager : IGpsSimulationManager
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOsrmRoutingService _osrmService;
    private readonly ILogger<GpsSimulationManager> _logger;
    private readonly ConcurrentDictionary<int, ActiveSimulationVehicle> _vehicles = new();
    private bool _isInitialized = false;
    private readonly SemaphoreSlim _initLock = new(1, 1);

    public GpsSimulationManager(
        IServiceScopeFactory scopeFactory,
        IOsrmRoutingService osrmService,
        ILogger<GpsSimulationManager> logger)
    {
        _scopeFactory = scopeFactory;
        _osrmService = osrmService;
        _logger = logger;
    }

    public async Task InitializeFromDatabaseAsync(CancellationToken cancellationToken = default)
    {
        if (_isInitialized) return;
        await _initLock.WaitAsync(cancellationToken);
        try
        {
            if (_isInitialized) return;

            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

            var configs = await context.SimulatorConfigurations
                .Include(s => s.Vehicle)
                .Include(s => s.Route)
                .Where(s => s.Vehicle != null && !s.Vehicle.IsDeleted)
                .ToListAsync(cancellationToken);

            foreach (var cfg in configs)
            {
                var vehicle = cfg.Vehicle!;
                var route = cfg.Route;

                var points = new List<RoutePoint>();
                if (route != null && !string.IsNullOrWhiteSpace(route.RouteCoordinates))
                {
                    try
                    {
                        var rawCoords = JsonSerializer.Deserialize<double[][]>(route.RouteCoordinates);
                        if (rawCoords != null)
                        {
                            foreach (var c in rawCoords)
                            {
                                points.Add(new RoutePoint(c[0], c[1]));
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to parse saved route coordinates for RouteId {RouteId}", route.Id);
                    }
                }

                if (!points.Any())
                {
                    var fallback = await _osrmService.GetDrivingRouteAsync(30.9010, 75.8573, 31.3260, 75.5762, cancellationToken);
                    points = fallback.Coordinates;
                }

                var activeVeh = new ActiveSimulationVehicle
                {
                    VehicleId = vehicle.Id,
                    VehicleNumber = vehicle.VehicleNumber,
                    VehicleName = vehicle.VehicleName,
                    IsRunning = cfg.IsRunning,
                    SpeedMultiplier = cfg.SimulationSpeedMultiplier,
                    RouteId = route?.Id ?? 1,
                    RouteName = route?.Name ?? "NH44 Highway Route",
                    RouteCoordinates = points,
                    CurrentIndex = cfg.CurrentCoordinateIndex % Math.Max(1, points.Count),
                    CurrentSpeed = cfg.IsRunning ? 48.0m : 0m,
                    TargetSpeed = vehicle.MaximumSpeed > 0 ? Math.Min(vehicle.MaximumSpeed * 0.75m, 65m) : 50m,
                    LoopRoute = cfg.LoopRoute
                };

                _vehicles[vehicle.Id] = activeVeh;
            }

            _isInitialized = true;
            _logger.LogInformation("GpsSimulationManager initialized with {Count} vehicles", _vehicles.Count);
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<SimulatorStatusDto> GetStatusAsync()
    {
        await InitializeFromDatabaseAsync();

        var vehicleList = _vehicles.Values.Select(v =>
        {
            var curCoord = v.RouteCoordinates.Count > v.CurrentIndex ? v.RouteCoordinates[v.CurrentIndex] : null;
            var progress = v.RouteCoordinates.Count > 0 ? (int)((v.CurrentIndex / (double)v.RouteCoordinates.Count) * 100) : 0;

            return new VehicleSimulatorStateDto
            {
                VehicleId = v.VehicleId,
                VehicleNumber = v.VehicleNumber,
                VehicleName = v.VehicleName,
                IsRunning = v.IsRunning,
                SpeedMultiplier = v.SpeedMultiplier,
                CurrentSpeed = v.CurrentSpeed,
                RouteName = v.RouteName,
                RouteProgressPercent = progress,
                Latitude = (decimal)(curCoord?.Latitude ?? 30.9010),
                Longitude = (decimal)(curCoord?.Longitude ?? 75.8573)
            };
        }).ToList();

        return new SimulatorStatusDto
        {
            AnyRunning = _vehicles.Values.Any(v => v.IsRunning),
            ActiveCount = _vehicles.Values.Count(v => v.IsRunning),
            TotalSimulatedVehicles = _vehicles.Count,
            Vehicles = vehicleList
        };
    }

    public async Task<bool> StartVehicleSimulationAsync(int vehicleId)
    {
        await InitializeFromDatabaseAsync();
        if (_vehicles.TryGetValue(vehicleId, out var veh))
        {
            veh.IsRunning = true;
            veh.CurrentSpeed = veh.TargetSpeed;
            await PersistVehicleRunningState(vehicleId, true);
            return true;
        }
        return false;
    }

    public async Task<bool> PauseVehicleSimulationAsync(int vehicleId)
    {
        await InitializeFromDatabaseAsync();
        if (_vehicles.TryGetValue(vehicleId, out var veh))
        {
            veh.IsRunning = false;
            veh.CurrentSpeed = 0m;
            await PersistVehicleRunningState(vehicleId, false);
            return true;
        }
        return false;
    }

    public async Task<bool> ResumeVehicleSimulationAsync(int vehicleId)
    {
        return await StartVehicleSimulationAsync(vehicleId);
    }

    public async Task<bool> StopVehicleSimulationAsync(int vehicleId)
    {
        await InitializeFromDatabaseAsync();
        if (_vehicles.TryGetValue(vehicleId, out var veh))
        {
            veh.IsRunning = false;
            veh.CurrentSpeed = 0m;
            veh.CurrentIndex = 0;
            await PersistVehicleRunningState(vehicleId, false);
            return true;
        }
        return false;
    }

    public async Task StartAllAsync()
    {
        await InitializeFromDatabaseAsync();
        foreach (var v in _vehicles.Values)
        {
            v.IsRunning = true;
            v.CurrentSpeed = v.TargetSpeed;
        }
        await PersistAllRunningStates(true);
    }

    public async Task StopAllAsync()
    {
        await InitializeFromDatabaseAsync();
        foreach (var v in _vehicles.Values)
        {
            v.IsRunning = false;
            v.CurrentSpeed = 0m;
        }
        await PersistAllRunningStates(false);
    }

    public async Task SetSpeedMultiplierAsync(int? vehicleId, decimal multiplier)
    {
        await InitializeFromDatabaseAsync();
        var clamped = Math.Clamp(multiplier, 0.5m, 10.0m);
        if (vehicleId.HasValue && _vehicles.TryGetValue(vehicleId.Value, out var veh))
        {
            veh.SpeedMultiplier = clamped;
        }
        else
        {
            foreach (var v in _vehicles.Values)
            {
                v.SpeedMultiplier = clamped;
            }
        }
    }

    public IReadOnlyCollection<ActiveSimulationVehicle> GetActiveVehicles()
    {
        return _vehicles.Values.ToList().AsReadOnly();
    }

    private async Task PersistVehicleRunningState(int vehicleId, bool isRunning)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
            var cfg = await context.SimulatorConfigurations.FirstOrDefaultAsync(s => s.VehicleId == vehicleId);
            if (cfg != null)
            {
                cfg.IsRunning = isRunning;
                await context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist simulator config for vehicle {Id}", vehicleId);
        }
    }

    private async Task PersistAllRunningStates(bool isRunning)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
            var configs = await context.SimulatorConfigurations.ToListAsync();
            foreach (var c in configs)
            {
                c.IsRunning = isRunning;
            }
            await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist all simulator configs");
        }
    }
}
