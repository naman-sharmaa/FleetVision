using Microsoft.AspNetCore.Mvc;
using FleetVision.Application.Interfaces;

namespace FleetVision.Web.Controllers;

public class TripsController : Controller
{
    private readonly IFleetDataStore _store;

    public TripsController(IFleetDataStore store)
    {
        _store = store;
    }

    public async Task<IActionResult> Index(int? vehicleId, int page = 1)
    {
        ViewData["Title"] = "Trip History & Diagnostics";
        ViewData["Subtitle"] = "Review completed journeys, mileage, speed, and fuel consumption";

        if (vehicleId.HasValue)
            ViewBag.CurrentVehicleId = vehicleId;

        var allTrips = await _store.GetTripsAsync(vehicleId, limit: 200);
        int pageSize = 15;
        var total = allTrips.Count;
        var trips = allTrips.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        ViewBag.Vehicles = await _store.GetVehiclesAsync();

        return View(trips);
    }

    public async Task<IActionResult> Playback(long id)
    {
        var trip = await _store.GetTripByIdAsync(id);
        if (trip == null) return NotFound();

        ViewData["Title"] = $"Trip Replay #{trip.Id} – {trip.Vehicle?.VehicleNumber}";
        ViewData["Subtitle"] = "Interactive historical journey playback and speed diagnostics";

        var endTime = trip.EndedAt ?? DateTime.UtcNow;
        var locations = await _store.GetVehicleLocationsAsync(trip.VehicleId, trip.StartedAt, endTime, limit: 150);

        if (!locations.Any())
        {
            locations = await _store.GetVehicleLocationsAsync(trip.VehicleId, limit: 50);
        }

        ViewBag.Trip = trip;
        return View(locations);
    }
}
