using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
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
    private static readonly ConcurrentDictionary<(int VehicleId, int GeofenceId), DateTime> _lastGeofenceAlertTimes = new();
    private static readonly ConcurrentDictionary<int, DateTime> _lastOverspeedAlertTimes = new();
    private static readonly ConcurrentDictionary<int, (decimal Lat, decimal Lng)> _lastKnownPositions = new();
    private static readonly ConcurrentDictionary<int, DateTime> _lastSavedLocationTimes = new();

    private static readonly TimeSpan GeofenceAlertCooldown = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan OverspeedAlertCooldown = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan LocationPersistInterval = TimeSpan.FromSeconds(20);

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
        if (telemetry.Latitude < -90m || telemetry.Latitude > 90m ||
            telemetry.Longitude < -180m || telemetry.Longitude > 180m ||
            telemetry.Speed < 0m)
        {
            _logger.LogWarning("Invalid GPS coordinates or speed discarded: {Lat}, {Lon}, {Speed}",
                telemetry.Latitude, telemetry.Longitude, telemetry.Speed);
            return null;
        }

        using var scope = _scopeFactory.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IFleetDataStore>();

        var vehicle = await store.GetVehicleByNumberAsync(telemetry.VehicleNumber, cancellationToken);
        if (vehicle == null)
        {
            _logger.LogWarning("Telemetry received for unknown vehicle: {VehicleNumber}", telemetry.VehicleNumber);
            return null;
        }

        var recordedAt = telemetry.Timestamp ?? DateTime.UtcNow;
        var previousStatus = vehicle.Status;

        vehicle.LastLatitude = telemetry.Latitude;
        vehicle.LastLongitude = telemetry.Longitude;
        vehicle.LastKnownSpeed = telemetry.Speed;
        vehicle.LastHeading = telemetry.Heading;
        vehicle.LastTelemetryAt = recordedAt;

        var newStatus = telemetry.Speed > 3.0m ? VehicleStatus.Moving :
                        telemetry.IgnitionOn ? VehicleStatus.Idle : VehicleStatus.Offline;
        vehicle.Status = newStatus;

        decimal stepDistKm = 0m;
        if (_lastKnownPositions.TryGetValue(vehicle.Id, out var lastPos))
        {
            stepDistKm = (decimal)CalculateHaversineDistance((double)lastPos.Lat, (double)lastPos.Lng, (double)telemetry.Latitude, (double)telemetry.Longitude);
            if (stepDistKm > 0.005m && stepDistKm < 2.0m)
            {
                vehicle.CurrentFuelLevel = Math.Max(0m, vehicle.CurrentFuelLevel - (stepDistKm * 0.08m));
            }
        }
        _lastKnownPositions[vehicle.Id] = (telemetry.Latitude, telemetry.Longitude);

        await store.UpdateVehicleTelemetryAsync(vehicle, cancellationToken);

        // Persist breadcrumb only when vehicle moved meaningfully or interval elapsed
        var shouldPersistLocation = !_lastSavedLocationTimes.TryGetValue(vehicle.Id, out var lastSaved)
                                    || (recordedAt - lastSaved) >= LocationPersistInterval
                                    || stepDistKm >= 0.05m;

        if (shouldPersistLocation)
        {
            _lastSavedLocationTimes[vehicle.Id] = recordedAt;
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
            await store.AddVehicleLocationAsync(locationRecord, cancellationToken);
        }

        // Evaluate Geofences with baseline state initialization + cooldown + deduplication
        var activeGeofences = await store.GetGeofencesAsync(activeOnly: true, cancellationToken);
        foreach (var geofence in activeGeofences)
        {
            bool isInside = CheckIfInsideGeofence(geofence, (double)telemetry.Latitude, (double)telemetry.Longitude);
            var stateKey = (vehicle.Id, geofence.Id);

            // First observation establishes baseline state without triggering false startup alerts
            if (!_geofenceInsideStates.TryGetValue(stateKey, out var wasInside))
            {
                _geofenceInsideStates[stateKey] = isInside;
                continue;
            }

            if (!wasInside && isInside)
            {
                _geofenceInsideStates[stateKey] = true;

                // Entering a PermittedZone is normal operations — only RestrictedZone entry raises an alert
                if (geofence.GeofenceType == GeofenceType.RestrictedZone)
                {
                    await TryCreateGeofenceAlertAsync(store, vehicle, geofence, AlertType.GeofenceEntry, AlertSeverity.High,
                        $"Restricted Zone Entry: {geofence.Name}",
                        $"Vehicle {vehicle.VehicleNumber} entered restricted zone '{geofence.Name}' at {telemetry.Speed:F1} km/h.",
                        telemetry, recordedAt, cancellationToken);
                }
            }
            else if (wasInside && !isInside)
            {
                _geofenceInsideStates[stateKey] = false;

                // Leaving a PermittedZone raises an alert; leaving a RestrictedZone is normal recovery
                if (geofence.GeofenceType == GeofenceType.PermittedZone)
                {
                    await TryCreateGeofenceAlertAsync(store, vehicle, geofence, AlertType.GeofenceExit, AlertSeverity.Medium,
                        $"Hub Departure: {geofence.Name}",
                        $"Vehicle {vehicle.VehicleNumber} exited permitted zone '{geofence.Name}'.",
                        telemetry, recordedAt, cancellationToken);
                }
            }
        }

        // Overspeeding Detection with 10-minute cooldown & unacknowledged deduplication
        if (telemetry.Speed > vehicle.MaximumSpeed && vehicle.MaximumSpeed > 0)
        {
            var canTrigger = !_lastOverspeedAlertTimes.TryGetValue(vehicle.Id, out var lastAlertTime)
                             || (recordedAt - lastAlertTime) >= OverspeedAlertCooldown;

            if (canTrigger && !await store.HasUnacknowledgedAlertAsync(vehicle.Id, AlertType.Overspeeding, null, cancellationToken))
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
                await store.CreateAlertAsync(alert, cancellationToken);
                await BroadcastAlertAsync(alert, vehicle, cancellationToken);
            }
        }

        // Manage Active Trip Lifecycle
        var activeTrip = await store.GetActiveTripForVehicleAsync(vehicle.Id, cancellationToken);
        if (telemetry.Speed > 5.0m && activeTrip == null)
        {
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
            await store.CreateTripAsync(activeTrip, cancellationToken);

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
            var tripStepDist = (decimal)CalculateHaversineDistance(
                (double)(activeTrip.EndLatitude ?? activeTrip.StartLatitude),
                (double)(activeTrip.EndLongitude ?? activeTrip.StartLongitude),
                (double)telemetry.Latitude,
                (double)telemetry.Longitude);

            if (tripStepDist > 0.005m && tripStepDist < 2.0m)
            {
                activeTrip.TotalDistance += tripStepDist;
                activeTrip.FuelConsumed += tripStepDist * 0.08m;
            }

            activeTrip.EndLatitude = telemetry.Latitude;
            activeTrip.EndLongitude = telemetry.Longitude;
            activeTrip.MaximumSpeed = Math.Max(activeTrip.MaximumSpeed, telemetry.Speed);

            var durationHours = (decimal)(recordedAt - activeTrip.StartedAt).TotalHours;
            if (durationHours > 0.01m)
            {
                activeTrip.AverageSpeed = Math.Round(activeTrip.TotalDistance / durationHours, 1);
            }

            await store.UpdateTripAsync(activeTrip, cancellationToken);
        }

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
        var store = scope.ServiceProvider.GetRequiredService<IFleetDataStore>();

        var vehicles = await store.GetVehiclesAsync(includeDeleted: false, cancellationToken);
        var activeAlertsCount = await store.GetActiveAlertsCountAsync(cancellationToken);

        var today = DateTime.UtcNow.Date;
        var allTrips = await store.GetTripsAsync(limit: 200, ct: cancellationToken);
        var tripsToday = allTrips.Where(t => t.StartedAt >= today).ToList();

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

    private async Task TryCreateGeofenceAlertAsync(
        IFleetDataStore store,
        Vehicle vehicle,
        Geofence geofence,
        AlertType alertType,
        AlertSeverity severity,
        string title,
        string description,
        IngestTelemetryDto telemetry,
        DateTime recordedAt,
        CancellationToken cancellationToken)
    {
        var key = (vehicle.Id, geofence.Id);
        if (_lastGeofenceAlertTimes.TryGetValue(key, out var lastTime) &&
            (recordedAt - lastTime) < GeofenceAlertCooldown)
        {
            return;
        }

        if (await store.HasUnacknowledgedAlertAsync(vehicle.Id, alertType, title, cancellationToken))
        {
            return;
        }

        _lastGeofenceAlertTimes[key] = recordedAt;
        _logger.LogInformation("Geofence alert triggered: {Title} ({Vehicle})", title, vehicle.VehicleNumber);

        var alert = new Alert
        {
            VehicleId = vehicle.Id,
            AlertType = alertType,
            Severity = severity,
            Title = title,
            Description = description,
            Latitude = telemetry.Latitude,
            Longitude = telemetry.Longitude,
            CreatedAt = recordedAt
        };
        await store.CreateAlertAsync(alert, cancellationToken);
        await BroadcastAlertAsync(alert, vehicle, cancellationToken);
    }

    private async Task BroadcastAlertAsync(Alert alert, Vehicle vehicle, CancellationToken cancellationToken)
    {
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
        const double R = 6371.0;
        var dLat = (lat2 - lat1) * Math.PI / 180.0;
        var dLon = (lon2 - lon1) * Math.PI / 180.0;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }
}
