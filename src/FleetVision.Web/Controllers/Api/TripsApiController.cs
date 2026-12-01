using Microsoft.AspNetCore.Mvc;
using FleetVision.Application.Interfaces;
using FleetVision.Core.DTOs;
using FleetVision.Core.Entities;

namespace FleetVision.Web.Controllers.Api;

[ApiController]
[Route("api/trips")]
public class TripsApiController : ControllerBase
{
    private readonly IFleetDataStore _store;

    public TripsApiController(IFleetDataStore store)
    {
        _store = store;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TripDto>>> GetTrips([FromQuery] int? vehicleId, [FromQuery] int limit = 50)
    {
        var list = await _store.GetTripsAsync(vehicleId, limit);
        return Ok(list.Select(ToDto).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<TripDto>> GetTrip(long id)
    {
        var t = await _store.GetTripByIdAsync(id);
        if (t == null) return NotFound();
        return Ok(ToDto(t));
    }

    [HttpGet("vehicle/{vehicleId}")]
    public async Task<ActionResult<IEnumerable<TripDto>>> GetTripsByVehicle(int vehicleId)
    {
        return await GetTrips(vehicleId);
    }

    private static TripDto ToDto(Trip t) => new()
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
    };
}
