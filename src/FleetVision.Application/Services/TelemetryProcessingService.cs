using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using FleetVision.Application.Hubs;
using FleetVision.Application.Interfaces;
using FleetVision.Core.DTOs;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;

namespace FleetVision.Application.Services;

public class TelemetryProcessingService : ITelemetryProcessingService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<VehicleTrackingHub> _hubContext;
    private readonly ILogger<TelemetryProcessingService> _logger;

    // In-memory state tracking to prevent duplicate spam alerts
    private static readonly ConcurrentDictionary<(int VehicleId, int GeofenceId), bool> _geofenceInsideStates = new();
    private static readonly ConcurrentDictionary<int, DateTime> _lastOverspeedAlertTimes = new();
    private static readonly ConcurrentDictionary<int, (decimal Lat, decimal Lng)> _lastKnownPositions = new();

    public TelemetryProcessingService(
        IServiceScopeFactory scopeFactory,
        IHubContext<VehicleTrackingHub> hubContext,
        ILogger<TelemetryProcessingService> logger)
    {
        _scopeFactory = scopeFactory;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task<VehicleTelemetryDto?> ProcessTelemetryAsync(IngestTelemetryDto telemetry, CancellationToken cancellationToken = default)
    {
        // 1. Validate Telemetry
        if (telemetry.Latitude < -90m || telemetry.Latitude > 90m ||
            telemetry.Longitude < -180m || telemetry.Longitude > 180m ||
            telemetry.Speed < 0m)
        {
            _logger.LogWarning("Invalid GPS coordinates or speed discarded: {Lat}, {Lon}, {Speed}",
                telemetry.Latitude, telemetry.Longitude, telemetry.Speed);
            return null;
        }

        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        // 2. Find Vehicle
        var vehicle = await context.Vehicles
            .Include(v => v.AssignedDrivers)
                .ThenInclude(d => d.User)
            .FirstOrDefaultAsync(v => v.VehicleNumber == telemetry.VehicleNumber && !v.IsDeleted, cancellationToken);

        if (vehicle == null)
        {
            _logger.LogWarning("Telemetry received for unknown vehicle: {VehicleNumber}", telemetry.VehicleNumber);
            return null;
        }

        var recordedAt = telemetry.Timestamp ?? DateTime.UtcNow;

        // 3. Update Vehicle Entity State
        var previousSpeed = vehicle.LastKnownSpeed ?? 0m;
        var previousStatus = vehicle.Status;

        vehicle.LastLatitude = telemetry.Latitude;
        vehicle.LastLongitude = telemetry.Longitude;
        vehicle.LastKnownSpeed = telemetry.Speed;
        vehicle.LastHeading = telemetry.Heading;
        vehicle.LastTelemetryAt = recordedAt;

        var newStatus = telemetry.Speed > 3.0m ? VehicleStatus.Moving :
                        telemetry.IgnitionOn ? VehicleStatus.Idle : VehicleStatus.Offline;
        vehicle.Status = newStatus;

        // Fuel consumption estimate (approx. 0.08L per km of travel)
        if (_lastKnownPositions.TryGetValue(vehicle.Id, out var lastPos))
        {
            var distKm = (decimal)CalculateHaversineDistance((double)lastPos.Lat, (double)lastPos.Lng, (double)telemetry.Latitude, (double)telemetry.Longitude);
            if (distKm > 0.005m && distKm < 2.0m) // discard unrealistic jumps
            {
                var fuelUsed = distKm * 0.08m;
                vehicle.CurrentFuelLevel = Math.Max(0m, vehicle.CurrentFuelLevel - fuelUsed);
            }
        }
        _lastKnownPositions[vehicle.Id] = (telemetry.Latitude, telemetry.Longitude);

        // 4. Record Location History
        var locationRecord = new VehicleLocation
        {
            VehicleId = vehicle.Id,
            Latitude = telemetry.Latitude,
            Longitude = telemetry.Longitude,
            Speed = telemetry.Speed,
            Heading = telemetry.Heading,
            Altitude = telemetry.Altitude,
            Accuracy = telemetry.Accuracy,
            Source = string.IsNullOrEmpty(telemetry.DeviceId) ? "Simulator" : "Device",
            IgnitionOn = telemetry.IgnitionOn,
            RecordedAt = recordedAt
        };
        await context.VehicleLocations.AddAsync(locationRecord, cancellationToken);

        // 5. Evaluate Geofences
        var activeGeofences = await context.Geofences
            .AsNoTracking()
            .Where(g => g.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var geofence in activeGeofences)
        {
            bool isInside = CheckIfInsideGeofence(geofence, (double)telemetry.Latitude, (double)telemetry.Longitude);
            var stateKey = (vehicle.Id, geofence.Id);
            bool wasInside = _geofenceInsideStates.TryGetValue(stateKey, out var val) && val;

            if (!wasInside && isInside)
            {
                // Entered Geofence
                _geofenceInsideStates[stateKey] = true;
                _logger.LogInformation("Vehicle {VehicleNumber} entered geofence {GeofenceName}", vehicle.VehicleNumber, geofence.Name);

                var alertSeverity = geofence.GeofenceType == GeofenceType.RestrictedZone ? AlertSeverity.High : AlertSeverity.Medium;
                var alert = new Alert
                {
                    VehicleId = vehicle.Id,
                    AlertType = AlertType.GeofenceEntry,
                    Severity = alertSeverity,
                    Title = $"Geofence Entry: {geofence.Name}",
                    Description = $"Vehicle entered {geofence.GeofenceType} '{geofence.Name}' at {telemetry.Speed:F1} km/h.",
                    Latitude = telemetry.Latitude,
                    Longitude = telemetry.Longitude,
                    CreatedAt = recordedAt
                };
                await context.Alerts.AddAsync(alert, cancellationToken);

                // Broadcast Geofence & Alert SignalR events
                await _hubContext.Clients.All.SendAsync("GeofenceEntered", new
                {
                    vehicleId = vehicle.Id,
                    vehicleNumber = vehicle.VehicleNumber,
                    geofenceId = geofence.Id,
                    geofenceName = geofence.Name,
                    latitude = telemetry.Latitude,
                    longitude = telemetry.Longitude,
                    timestamp = recordedAt
                }, cancellationToken);

                await _hubContext.Clients.All.SendAsync("NewAlert", new AlertDto
                {
                    Id = alert.Id,
                    VehicleId = vehicle.Id,
                    VehicleNumber = vehicle.VehicleNumber,
                    VehicleName = vehicle.VehicleName,
                    AlertType = alert.AlertType,
                    Severity = alert.Severity,
                    Title = alert.Title,
                    Description = alert.Description,
                    Latitude = alert.Latitude,
                    Longitude = alert.Longitude,
                    CreatedAt = alert.CreatedAt
                }, cancellationToken);
            }
            else if (wasInside && !isInside)
            {
                // Exited Geofence
                _geofenceInsideStates[stateKey] = false;
                _logger.LogInformation("Vehicle {VehicleNumber} exited geofence {GeofenceName}", vehicle.VehicleNumber, geofence.Name);

                var alertSeverity = geofence.GeofenceType == GeofenceType.PermittedZone ? AlertSeverity.Critical : AlertSeverity.Low;
                var alert = new Alert
                {
                    VehicleId = vehicle.Id,
                    AlertType = AlertType.GeofenceExit,
                    Severity = alertSeverity,
                    Title = $"Geofence Exit: {geofence.Name}",
                    Description = $"Vehicle left {geofence.GeofenceType} '{geofence.Name}'.",
                    Latitude = telemetry.Latitude,
                    Longitude = telemetry.Longitude,
                    CreatedAt = recordedAt
                };
                await context.Alerts.AddAsync(alert, cancellationToken);

                await _hubContext.Clients.All.SendAsync("GeofenceExited", new
                {
                    vehicleId = vehicle.Id,
                    vehicleNumber = vehicle.VehicleNumber,
                    geofenceId = geofence.Id,
                    geofenceName = geofence.Name,
                    latitude = telemetry.Latitude,
                    longitude = telemetry.Longitude,
                    timestamp = recordedAt
                }, cancellationToken);

                await _hubContext.Clients.All.SendAsync("NewAlert", new AlertDto
                {
                    Id = alert.Id,
                    VehicleId = vehicle.Id,
                    VehicleNumber = vehicle.VehicleNumber,
                    VehicleName = vehicle.VehicleName,
                    AlertType = alert.AlertType,
                    Severity = alert.Severity,
                    Title = alert.Title,
                    Description = alert.Description,
                    Latitude = alert.Latitude,
                    Longitude = alert.Longitude,
                    CreatedAt = alert.CreatedAt
                }, cancellationToken);
            }
        }

        // 6. Overspeeding Detection
        if (telemetry.Speed > vehicle.MaximumSpeed && vehicle.MaximumSpeed > 0)
        {
            var shouldTriggerOverspeed = true;
            if (_lastOverspeedAlertTimes.TryGetValue(vehicle.Id, out var lastAlertTime))
            {
                if ((recordedAt - lastAlertTime).TotalMinutes < 2)
                {
                    shouldTriggerOverspeed = false;
                }
            }

            if (shouldTriggerOverspeed)
            {
                _lastOverspeedAlertTimes[vehicle.Id] = recordedAt;
                var alert = new Alert
                {
                    VehicleId = vehicle.Id,
                    AlertType = AlertType.Overspeeding,
                    Severity = AlertSeverity.High,
                    Title = $"Overspeeding Detected ({telemetry.Speed:F1} km/h)",
                    Description = $"Vehicle {vehicle.VehicleNumber} exceeded maximum speed threshold of {vehicle.MaximumSpeed:F0} km/h.",
                    Latitude = telemetry.Latitude,
                    Longitude = telemetry.Longitude,
                    CreatedAt = recordedAt
                };
                await context.Alerts.AddAsync(alert, cancellationToken);

                await _hubContext.Clients.All.SendAsync("NewAlert", new AlertDto
                {
                    Id = alert.Id,
                    VehicleId = vehicle.Id,
                    VehicleNumber = vehicle.VehicleNumber,
                    VehicleName = vehicle.VehicleName,
                    AlertType = alert.AlertType,
                    Severity = alert.Severity,
                    Title = alert.Title,
                    Description = alert.Description,
                    Latitude = alert.Latitude,
                    Longitude = alert.Longitude,
                    CreatedAt = alert.CreatedAt
                }, cancellationToken);
            }
        }

        // 7. Manage Active Trip Lifecycle
        var activeTrip = await context.Trips
            .FirstOrDefaultAsync(t => t.VehicleId == vehicle.Id && t.TripStatus == TripStatus.InProgress, cancellationToken);

        if (telemetry.Speed > 5.0m && activeTrip == null)
        {
            // Start Trip
            var assignedDriver = vehicle.AssignedDrivers.FirstOrDefault();
            activeTrip = new Trip
            {
                VehicleId = vehicle.Id,
                DriverId = assignedDriver?.Id,
                StartLatitude = telemetry.Latitude,
                StartLongitude = telemetry.Longitude,
                StartedAt = recordedAt,
                TotalDistance = 0m,
                AverageSpeed = telemetry.Speed,
                MaximumSpeed = telemetry.Speed,
                TripStatus = TripStatus.InProgress,
                FuelConsumed = 0m
            };
            await context.Trips.AddAsync(activeTrip, cancellationToken);

            await _hubContext.Clients.All.SendAsync("TripStarted", new
            {
                tripId = activeTrip.Id,
                vehicleId = vehicle.Id,
                vehicleNumber = vehicle.VehicleNumber,
                startTime = recordedAt,
                startLatitude = telemetry.Latitude,
                startLongitude = telemetry.Longitude
            }, cancellationToken);
        }
        else if (activeTrip != null)
        {
            // Accumulate distance
            var stepDist = (decimal)CalculateHaversineDistance(
                (double)(activeTrip.EndLatitude ?? activeTrip.StartLatitude),
                (double)(activeTrip.EndLongitude ?? activeTrip.StartLongitude),
                (double)telemetry.Latitude,
                (double)telemetry.Longitude);

            if (stepDist > 0.005m && stepDist < 2.0m)
            {
                activeTrip.TotalDistance += stepDist;
                activeTrip.FuelConsumed += stepDist * 0.08m;
            }

            activeTrip.EndLatitude = telemetry.Latitude;
            activeTrip.EndLongitude = telemetry.Longitude;
            activeTrip.MaximumSpeed = Math.Max(activeTrip.MaximumSpeed, telemetry.Speed);
            
            var durationHours = (decimal)(recordedAt - activeTrip.StartedAt).TotalHours;
            if (durationHours > 0.01m)
            {
                activeTrip.AverageSpeed = Math.Round(activeTrip.TotalDistance / durationHours, 1);
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        // 8. Construct Telemetry DTO
        var assignedDriverName = vehicle.AssignedDrivers.FirstOrDefault()?.User?.FullName ?? "Unassigned";
        var telemetryDto = new VehicleTelemetryDto
        {
            VehicleId = vehicle.Id,
            VehicleNumber = vehicle.VehicleNumber,
            VehicleName = vehicle.VehicleName,
            VehicleType = vehicle.VehicleType,
            Latitude = telemetry.Latitude,
            Longitude = telemetry.Longitude,
            Speed = telemetry.Speed,
            Heading = telemetry.Heading,
            Altitude = telemetry.Altitude,
            Accuracy = telemetry.Accuracy,
            IgnitionOn = telemetry.IgnitionOn,
            Status = newStatus,
            CurrentFuelLevel = vehicle.CurrentFuelLevel,
            FuelCapacity = vehicle.FuelCapacity,
            DriverName = assignedDriverName,
            Timestamp = recordedAt
        };

        // 9. Real-Time SignalR Broadcasts
        await _hubContext.Clients.All.SendAsync("VehicleLocationUpdated", telemetryDto, cancellationToken);
        await _hubContext.Clients.Group($"Vehicle_{vehicle.Id}").SendAsync("VehicleLocationUpdated", telemetryDto, cancellationToken);

        if (previousStatus != newStatus)
        {
            await _hubContext.Clients.All.SendAsync("VehicleStatusChanged", new
            {
                vehicleId = vehicle.Id,
                vehicleNumber = vehicle.VehicleNumber,
                oldStatus = previousStatus.ToString(),
                newStatus = newStatus.ToString(),
                timestamp = recordedAt
            }, cancellationToken);
        }

        return telemetryDto;
    }

    public async Task<FleetStatsDto> GetFleetStatsAsync(CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var vehicles = await context.Vehicles.AsNoTracking().Where(v => !v.IsDeleted).ToListAsync(cancellationToken);
        var activeAlertsCount = await context.Alerts.AsNoTracking().CountAsync(a => !a.IsAcknowledged, cancellationToken);
        
        var today = DateTime.UtcNow.Date;
        var tripsToday = await context.Trips.AsNoTracking().Where(t => t.StartedAt >= today).ToListAsync(cancellationToken);

        var totalDist = tripsToday.Sum(t => t.TotalDistance);
        var totalFuel = tripsToday.Sum(t => t.FuelConsumed);
        var avgSpeed = vehicles.Where(v => v.LastKnownSpeed > 0).Select(v => v.LastKnownSpeed!.Value).DefaultIfEmpty(0m).Average();

        return new FleetStatsDto
        {
            TotalVehicles = vehicles.Count,
            MovingVehicles = vehicles.Count(v => v.Status == VehicleStatus.Moving),
            IdleVehicles = vehicles.Count(v => v.Status == VehicleStatus.Idle),
            OfflineVehicles = vehicles.Count(v => v.Status == VehicleStatus.Offline),
            ActiveAlerts = activeAlertsCount,
            TotalDistanceTodayKm = Math.Round(totalDist, 1),
            AverageSpeedKmH = Math.Round(avgSpeed, 1),
            TotalFuelConsumedLiters = Math.Round(totalFuel, 1)
        };
    }

    private static bool CheckIfInsideGeofence(Geofence geofence, double lat, double lon)
    {
        if (geofence.ShapeType == GeofenceShapeType.Circle)
        {
            var distMeters = CalculateHaversineDistance((double)geofence.CenterLatitude, (double)geofence.CenterLongitude, lat, lon) * 1000.0;
            return distMeters <= (double)geofence.Radius;
        }
        else if (geofence.ShapeType == GeofenceShapeType.Polygon && !string.IsNullOrWhiteSpace(geofence.PolygonCoordinates))
        {
            try
            {
                var coords = JsonSerializer.Deserialize<double[][]>(geofence.PolygonCoordinates);
                if (coords != null && coords.Length >= 3)
                {
                    return IsPointInPolygon(lat, lon, coords);
                }
            }
            catch
            {
                // Fall back
            }
        }
        return false;
    }

    private static bool IsPointInPolygon(double lat, double lon, double[][] polygon)
    {
        bool inside = false;
        int j = polygon.Length - 1;
        for (int i = 0; i < polygon.Length; i++)
        {
            double yi = polygon[i][0], xi = polygon[i][1];
            double yj = polygon[j][0], xj = polygon[j][1];

            if (((yi > lat) != (yj > lat)) && (lon < (xj - xi) * (lat - yi) / (yj - yi) + xi))
            {
                inside = !inside;
            }
            j = i;
        }
        return inside;
    }

    private static double CalculateHaversineDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0; // km
        var dLat = (lat2 - lat1) * Math.PI / 180.0;
        var dLon = (lon2 - lon1) * Math.PI / 180.0;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }
}
