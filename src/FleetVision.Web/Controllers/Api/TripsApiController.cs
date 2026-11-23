using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FleetVision.Core.DTOs;
using FleetVision.Infrastructure.Data;

namespace FleetVision.Web.Controllers.Api;

[ApiController]
[Route("api/trips")]
public class TripsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public TripsApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TripDto>>> GetTrips([FromQuery] int? vehicleId, [FromQuery] int limit = 50)
    {
        var query = _context.Trips
            .AsNoTracking()
            .Include(t => t.Vehicle)
            .Include(t => t.Driver)!.ThenInclude(d => d!.User)
            .AsQueryable();

        if (vehicleId.HasValue)
        {
            query = query.Where(t => t.VehicleId == vehicleId.Value);
        }

        var list = await query
            .OrderByDescending(t => t.StartedAt)
            .Take(limit)
            .Select(t => new TripDto
            {
                Id = t.Id,
                VehicleId = t.VehicleId,
                VehicleNumber = t.Vehicle != null ? t.Vehicle.VehicleNumber : "",
                VehicleName = t.Vehicle != null ? t.Vehicle.VehicleName : "",
                DriverId = t.DriverId,
                DriverName = t.Driver != null && t.Driver.User != null ? t.Driver.User.FullName : "Unassigned",
                StartLatitude = t.StartLatitude,
                StartLongitude = t.StartLongitude,
                EndLatitude = t.EndLatitude,
                EndLongitude = t.EndLongitude,
                StartedAt = t.StartedAt,
                EndedAt = t.EndedAt,
                TotalDistance = t.TotalDistance,
                AverageSpeed = t.AverageSpeed,
                MaximumSpeed = t.MaximumSpeed,
                TripStatus = t.TripStatus,
                FuelConsumed = t.FuelConsumed
            })
            .ToListAsync();

        return Ok(list);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<TripDto>> GetTrip(long id)
    {
        var t = await _context.Trips
            .AsNoTracking()
            .Include(t => t.Vehicle)
            .Include(t => t.Driver)!.ThenInclude(d => d!.User)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (t == null) return NotFound();

        return Ok(new TripDto
        {
            Id = t.Id,
            VehicleId = t.VehicleId,
            VehicleNumber = t.Vehicle?.VehicleNumber ?? "",
            VehicleName = t.Vehicle?.VehicleName ?? "",
            DriverId = t.DriverId,
            DriverName = t.Driver?.User?.FullName ?? "Unassigned",
            StartLatitude = t.StartLatitude,
            StartLongitude = t.StartLongitude,
            EndLatitude = t.EndLatitude,
            EndLongitude = t.EndLongitude,
            StartedAt = t.StartedAt,
            EndedAt = t.EndedAt,
            TotalDistance = t.TotalDistance,
            AverageSpeed = t.AverageSpeed,
            MaximumSpeed = t.MaximumSpeed,
            TripStatus = t.TripStatus,
            FuelConsumed = t.FuelConsumed
        });
    }

    [HttpGet("vehicle/{vehicleId}")]
    public async Task<ActionResult<IEnumerable<TripDto>>> GetTripsByVehicle(int vehicleId)
    {
        return await GetTrips(vehicleId);
    }
}
