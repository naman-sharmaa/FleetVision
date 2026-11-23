using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FleetVision.Core.DTOs;
using FleetVision.Infrastructure.Data;

namespace FleetVision.Web.Controllers.Api;

[ApiController]
[Route("api/tracking")]
public class TrackingApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public TrackingApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("live")]
    public async Task<ActionResult<IEnumerable<VehicleTelemetryDto>>> GetLiveVehicles()
    {
        var vehicles = await _context.Vehicles
            .AsNoTracking()
            .Include(v => v.AssignedDrivers).ThenInclude(d => d.User)
            .Where(v => !v.IsDeleted)
            .ToListAsync();

        var list = vehicles.Select(v => new VehicleTelemetryDto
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
        }).ToList();

        return Ok(list);
    }

    [HttpGet("vehicle/{id}")]
    public async Task<ActionResult<VehicleTelemetryDto>> GetVehicleLive(int id)
    {
        var v = await _context.Vehicles
            .AsNoTracking()
            .Include(v => v.AssignedDrivers).ThenInclude(d => d.User)
            .FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);

        if (v == null) return NotFound();

        return Ok(new VehicleTelemetryDto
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
        });
    }

    [HttpGet("history/{id}")]
    public async Task<ActionResult<IEnumerable<object>>> GetVehicleHistory(int id, [FromQuery] int limit = 100)
    {
        var history = await _context.VehicleLocations
            .AsNoTracking()
            .Where(l => l.VehicleId == id)
            .OrderByDescending(l => l.RecordedAt)
            .Take(limit)
            .OrderBy(l => l.RecordedAt)
            .Select(l => new
            {
                latitude = l.Latitude,
                longitude = l.Longitude,
                speed = l.Speed,
                heading = l.Heading,
                recordedAt = l.RecordedAt
            })
            .ToListAsync();

        return Ok(history);
    }
}
