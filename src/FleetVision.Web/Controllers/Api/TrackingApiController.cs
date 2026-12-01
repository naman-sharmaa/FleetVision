using Microsoft.AspNetCore.Mvc;
using FleetVision.Application.Interfaces;
using FleetVision.Core.DTOs;
using FleetVision.Core.Entities;

namespace FleetVision.Web.Controllers.Api;

[ApiController]
[Route("api/tracking")]
public class TrackingApiController : ControllerBase
{
    private readonly IFleetDataStore _store;

    public TrackingApiController(IFleetDataStore store)
    {
        _store = store;
    }

    [HttpGet("live")]
    public async Task<ActionResult<IEnumerable<VehicleTelemetryDto>>> GetLiveVehicles()
    {
        var vehicles = await _store.GetVehiclesAsync();
        return Ok(vehicles.Select(ToTelemetryDto).ToList());
    }

    [HttpGet("vehicle/{id}")]
    public async Task<ActionResult<VehicleTelemetryDto>> GetVehicleLive(int id)
    {
        var v = await _store.GetVehicleByIdAsync(id);
        if (v == null) return NotFound();
        return Ok(ToTelemetryDto(v));
    }

    [HttpGet("history/{id}")]
    public async Task<ActionResult<IEnumerable<object>>> GetVehicleHistory(int id, [FromQuery] int limit = 100)
    {
        var history = await _store.GetVehicleLocationsAsync(id, limit: limit);
        var result = history.Select(l => new
        {
            latitude = l.Latitude,
            longitude = l.Longitude,
            speed = l.Speed,
            heading = l.Heading,
            recordedAt = l.RecordedAt
        }).ToList();

        return Ok(result);
    }

    private static VehicleTelemetryDto ToTelemetryDto(Vehicle v) => new()
    {
        VehicleId = v.Id,
        VehicleNumber = v.VehicleNumber,
        VehicleName = v.VehicleName,
        VehicleType = v.VehicleType,
        Latitude = v.LastLatitude ?? 30.9010m,
        Longitude = v.LastLongitude ?? 75.8573m,
        Speed = v.LastKnownSpeed ?? 0m,
        Heading = v.LastHeading ?? 0m,
        Altitude = 245m,
        Accuracy = 4.5m,
        IgnitionOn = v.Status != Core.Enums.VehicleStatus.Offline,
        Status = v.Status,
        CurrentFuelLevel = v.CurrentFuelLevel,
        FuelCapacity = v.FuelCapacity,
        DriverName = v.AssignedDrivers.FirstOrDefault()?.User?.FullName ?? "Unassigned",
        Timestamp = v.LastTelemetryAt ?? DateTime.UtcNow
    };
}
