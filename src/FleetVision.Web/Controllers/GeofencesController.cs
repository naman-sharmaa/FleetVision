using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FleetVision.Application.Interfaces;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;

namespace FleetVision.Web.Controllers;

[Authorize(Roles = "Admin")]
public class GeofencesController : Controller
{
    private readonly IFleetDataStore _store;

    public GeofencesController(IFleetDataStore store)
    {
        _store = store;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Geofencing & Boundary Control";
        ViewData["Subtitle"] = "Define virtual perimeters, restricted zones, and logistics hubs";

        var geofences = await _store.GetGeofencesAsync();
        return View(geofences);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, string description, GeofenceShapeType shapeType, GeofenceType geofenceType, decimal centerLatitude, decimal centerLongitude, decimal radius, string? polygonCoordinates)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["ErrorMessage"] = "Geofence name is required.";
            return RedirectToAction(nameof(Index));
        }

        var geofence = new Geofence
        {
            Name = name.Trim(),
            Description = description?.Trim() ?? "",
            ShapeType = shapeType,
            GeofenceType = geofenceType,
            CenterLatitude = centerLatitude,
            CenterLongitude = centerLongitude,
            Radius = radius > 0 ? radius : 500m,
            PolygonCoordinates = polygonCoordinates,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _store.CreateGeofenceAsync(geofence);
        TempData["SuccessMessage"] = $"Geofence '{geofence.Name}' created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var geofence = await _store.GetGeofenceByIdAsync(id);
        if (geofence == null) return NotFound();

        geofence.IsActive = !geofence.IsActive;
        await _store.UpdateGeofenceAsync(geofence);

        TempData["InfoMessage"] = $"Geofence '{geofence.Name}' is now {(geofence.IsActive ? "active" : "inactive")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var geofence = await _store.GetGeofenceByIdAsync(id);
        if (geofence == null) return NotFound();

        await _store.DeleteGeofenceAsync(id);
        TempData["SuccessMessage"] = $"Geofence '{geofence.Name}' deleted.";
        return RedirectToAction(nameof(Index));
    }
}
