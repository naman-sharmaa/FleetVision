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

        await Task.Delay(3000, stoppingToken);

        try
        {
            await _simulationManager.InitializeFromDatabaseAsync(stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize GpsSimulationManager in background service");
        }

        const int tickIntervalMs = 2000;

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

                        var p1 = veh.RouteCoordinates[veh.CurrentIndex];
                        var nextIdx = (veh.CurrentIndex + 1) % veh.RouteCoordinates.Count;
                        var p2 = veh.RouteCoordinates[nextIdx];

                        // Handle temporary realistic traffic stops
                        if (veh.IdleStopRemainingTicks > 0)
                        {
                            veh.IdleStopRemainingTicks--;
                            veh.CurrentSpeed = 0m;

                            var stopLat = p1.Latitude + (p2.Latitude - p1.Latitude) * veh.SegmentProgress;
                            var stopLng = p1.Longitude + (p2.Longitude - p1.Longitude) * veh.SegmentProgress;

                            await telemetryService.ProcessTelemetryAsync(new IngestTelemetryDto
                            {
                                VehicleNumber = veh.VehicleNumber,
                                Latitude = (decimal)stopLat,
                                Longitude = (decimal)stopLng,
                                Speed = 0m,
                                Heading = veh.CurrentHeading,
                                Altitude = 245m,
                                Accuracy = 4m,
                                IgnitionOn = true,
                                Timestamp = DateTime.UtcNow
                            }, stoppingToken);
                            continue;
                        }

                        // Occasional brief traffic stop (~1% per tick)
                        if (_random.NextDouble() < 0.01)
                        {
                            veh.IdleStopRemainingTicks = 2;
                            veh.CurrentSpeed = 0m;
                        }

                        // Realistic cruising speed safely under MaximumSpeed
                        var speedJitter = (decimal)(_random.NextDouble() * 4.0 - 2.0);
                        var safeMax = Math.Max(35m, veh.MaximumSpeed - 5m);
                        veh.CurrentSpeed = Math.Clamp(veh.TargetSpeed + speedJitter, 30m, safeMax);

                        // Advance smoothly along the current road segment based on real speed * multiplier * elapsed time
                        var segmentKm = Math.Max(0.05, CalculateHaversineKm(p1.Latitude, p1.Longitude, p2.Latitude, p2.Longitude));
                        var stepKm = ((double)veh.CurrentSpeed / 3600.0) * (tickIntervalMs / 1000.0) * (double)veh.SpeedMultiplier * 12.0;
                        veh.SegmentProgress += stepKm / segmentKm;

                        while (veh.SegmentProgress >= 1.0)
                        {
                            veh.SegmentProgress -= 1.0;
                            veh.CurrentIndex = (veh.CurrentIndex + 1) % veh.RouteCoordinates.Count;
                            p1 = veh.RouteCoordinates[veh.CurrentIndex];
                            nextIdx = (veh.CurrentIndex + 1) % veh.RouteCoordinates.Count;
                            p2 = veh.RouteCoordinates[nextIdx];
                        }

                        var lat = p1.Latitude + (p2.Latitude - p1.Latitude) * veh.SegmentProgress;
                        var lng = p1.Longitude + (p2.Longitude - p1.Longitude) * veh.SegmentProgress;
                        veh.CurrentHeading = (decimal)CalculateHeading(p1.Latitude, p1.Longitude, p2.Latitude, p2.Longitude);

                        await telemetryService.ProcessTelemetryAsync(new IngestTelemetryDto
                        {
                            VehicleNumber = veh.VehicleNumber,
                            Latitude = (decimal)lat,
                            Longitude = (decimal)lng,
                            Speed = veh.CurrentSpeed,
                            Heading = veh.CurrentHeading,
                            Altitude = 240m + (decimal)(_random.NextDouble() * 4.0),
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

            await Task.Delay(tickIntervalMs, stoppingToken);
        }

        _logger.LogInformation("GpsSimulationBackgroundService stopped.");
    }

    private static double CalculateHaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0;
        var dLat = (lat2 - lat1) * Math.PI / 180.0;
        var dLon = (lon2 - lon1) * Math.PI / 180.0;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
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
