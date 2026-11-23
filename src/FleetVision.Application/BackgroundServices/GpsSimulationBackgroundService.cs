using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using FleetVision.Application.Interfaces;
using FleetVision.Core.DTOs;

namespace FleetVision.Application.BackgroundServices;

public class GpsSimulationBackgroundService : BackgroundService
{
    private readonly IGpsSimulationManager _simulationManager;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<GpsSimulationBackgroundService> _logger;
    private readonly Random _random = new();

    public GpsSimulationBackgroundService(
        IGpsSimulationManager simulationManager,
        IServiceScopeFactory scopeFactory,
        ILogger<GpsSimulationBackgroundService> logger)
    {
        _simulationManager = simulationManager;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("GpsSimulationBackgroundService started.");

        // Wait a few seconds on startup for web host to be ready
        await Task.Delay(3000, stoppingToken);

        try
        {
            await _simulationManager.InitializeFromDatabaseAsync(stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize GpsSimulationManager in background service");
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var vehicles = _simulationManager.GetActiveVehicles().Where(v => v.IsRunning).ToList();

                if (vehicles.Any())
                {
                    using var scope = _scopeFactory.CreateScope();
                    var telemetryService = scope.ServiceProvider.GetRequiredService<ITelemetryProcessingService>();

                    foreach (var veh in vehicles)
                    {
                        if (veh.RouteCoordinates.Count < 2) continue;

                        // Handle temporary traffic stops
                        if (veh.IdleStopRemainingTicks > 0)
                        {
                            veh.IdleStopRemainingTicks--;
                            veh.CurrentSpeed = 0m;

                            var stopCoord = veh.RouteCoordinates[veh.CurrentIndex];
                            await telemetryService.ProcessTelemetryAsync(new IngestTelemetryDto
                            {
                                VehicleNumber = veh.VehicleNumber,
                                Latitude = (decimal)stopCoord.Latitude,
                                Longitude = (decimal)stopCoord.Longitude,
                                Speed = 0m,
                                Heading = veh.CurrentHeading,
                                Altitude = 245m,
                                Accuracy = 4m,
                                IgnitionOn = true,
                                Timestamp = DateTime.UtcNow
                            }, stoppingToken);
                            continue;
                        }

                        // Random 2% chance of encountering a 3-second traffic light stop
                        if (_random.NextDouble() < 0.02)
                        {
                            veh.IdleStopRemainingTicks = 3;
                            veh.CurrentSpeed = 0m;
                        }

                        // Advance index
                        var prevIndex = veh.CurrentIndex;
                        veh.CurrentIndex = (veh.CurrentIndex + 1) % veh.RouteCoordinates.Count;

                        var p1 = veh.RouteCoordinates[prevIndex];
                        var p2 = veh.RouteCoordinates[veh.CurrentIndex];

                        // Calculate accurate heading between consecutive coordinates
                        veh.CurrentHeading = (decimal)CalculateHeading(p1.Latitude, p1.Longitude, p2.Latitude, p2.Longitude);

                        // Realistic speed variation
                        var speedJitter = (decimal)(_random.NextDouble() * 4.0 - 2.0);
                        veh.CurrentSpeed = Math.Clamp(veh.TargetSpeed + speedJitter, 20m, 95m);

                        // Feed telemetry into standard ingestion pipeline
                        await telemetryService.ProcessTelemetryAsync(new IngestTelemetryDto
                        {
                            VehicleNumber = veh.VehicleNumber,
                            Latitude = (decimal)p2.Latitude,
                            Longitude = (decimal)p2.Longitude,
                            Speed = veh.CurrentSpeed,
                            Heading = veh.CurrentHeading,
                            Altitude = 240m + (decimal)(_random.NextDouble() * 5.0),
                            Accuracy = 3.5m,
                            IgnitionOn = true,
                            Timestamp = DateTime.UtcNow
                        }, stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in GPS simulation step");
            }

            // Sleep interval adjusted for simulation multiplier
            var baseIntervalMs = 1500;
            var averageMultiplier = _simulationManager.GetActiveVehicles().Select(v => v.SpeedMultiplier).DefaultIfEmpty(2.0m).Average();
            var delayMs = Math.Max(250, (int)(baseIntervalMs / Math.Max(0.5m, averageMultiplier)));

            await Task.Delay(delayMs, stoppingToken);
        }

        _logger.LogInformation("GpsSimulationBackgroundService stopped.");
    }

    private static double CalculateHeading(double lat1, double lon1, double lat2, double lon2)
    {
        var dLon = (lon2 - lon1) * Math.PI / 180.0;
        var rLat1 = lat1 * Math.PI / 180.0;
        var rLat2 = lat2 * Math.PI / 180.0;

        var y = Math.Sin(dLon) * Math.Cos(rLat2);
        var x = Math.Cos(rLat1) * Math.Sin(rLat2) -
                Math.Sin(rLat1) * Math.Cos(rLat2) * Math.Cos(dLon);

        var brng = Math.Atan2(y, x) * 180.0 / Math.PI;
        return (brng + 360.0) % 360.0;
    }
}
