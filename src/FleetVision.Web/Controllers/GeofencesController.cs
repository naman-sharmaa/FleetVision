using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;
using FleetVision.Infrastructure.Data;

namespace FleetVision.Web.Controllers;

public class GeofencesController : Controller
{
    private readonly ApplicationDbContext _context;

    public GeofencesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Geofencing & Boundary Control";
        ViewData["Subtitle"] = "Define virtual perimeters, restricted zones, and logistics hubs";

        var geofences = await _context.Geofences
            .AsNoTracking()
            .OrderByDescending(g => g.CreatedAt)
            .ToListAsync();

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
            Name = name,
            Description = description ?? "",
            ShapeType = shapeType,
            GeofenceType = geofenceType,
            CenterLatitude = centerLatitude,
            CenterLongitude = centerLongitude,
            Radius = radius > 0 ? radius : 500m,
            PolygonCoordinates = polygonCoordinates,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _context.Geofences.AddAsync(geofence);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Geofence '{geofence.Name}' created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var geofence = await _context.Geofences.FindAsync(id);
        if (geofence == null) return NotFound();

        geofence.IsActive = !geofence.IsActive;
        await _context.SaveChangesAsync();

        TempData["InfoMessage"] = $"Geofence '{geofence.Name}' is now {(geofence.IsActive ? "active" : "inactive")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var geofence = await _context.Geofences.FindAsync(id);
        if (geofence == null) return NotFound();

        _context.Geofences.Remove(geofence);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Geofence '{geofence.Name}' deleted.";
        return RedirectToAction(nameof(Index));
    }
}
