using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using FleetVision.Application.Hubs;
using FleetVision.Core.DTOs;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;
using FleetVision.Infrastructure.Data;

namespace FleetVision.Web.Controllers;

public class AlertsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IHubContext<VehicleTrackingHub> _hubContext;

    public AlertsController(
        ApplicationDbContext context,
        IHubContext<VehicleTrackingHub> hubContext)
    {
        _context = context;
        _hubContext = hubContext;
    }

    public async Task<IActionResult> Index(string? severity, int? vehicleId, bool? unackOnly)
    {
        ViewData["Title"] = "Smart Alert Center";
        ViewData["Subtitle"] = "Real-time incident response, overspeeding, geofence, and SOS monitoring";

        var query = _context.Alerts
            .AsNoTracking()
            .Include(a => a.Vehicle)
            .AsQueryable();

        if (vehicleId.HasValue)
        {
            query = query.Where(a => a.VehicleId == vehicleId.Value);
            ViewBag.CurrentVehicleId = vehicleId;
        }

        if (!string.IsNullOrWhiteSpace(severity) && Enum.TryParse<AlertSeverity>(severity, true, out var sev))
        {
            query = query.Where(a => a.Severity == sev);
            ViewBag.CurrentSeverity = severity;
        }

        if (unackOnly == true)
        {
            query = query.Where(a => !a.IsAcknowledged);
            ViewBag.UnackOnly = true;
        }

        var alerts = await query.OrderByDescending(a => a.CreatedAt).Take(100).ToListAsync();
        var vehicles = await _context.Vehicles.Where(v => !v.IsDeleted).ToListAsync();
        ViewBag.Vehicles = vehicles;

        return View(alerts);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Acknowledge(long id)
    {
        var alert = await _context.Alerts.FindAsync(id);
        if (alert == null) return NotFound();

        alert.IsAcknowledged = true;
        alert.AcknowledgedBy = User.Identity?.Name ?? "Administrator";
        alert.AcknowledgedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Alert #{id} marked as acknowledged.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TriggerSos(int vehicleId)
    {
        var vehicle = await _context.Vehicles.FindAsync(vehicleId);
        if (vehicle == null) return NotFound();

        var alert = new Alert
        {
            VehicleId = vehicle.Id,
            AlertType = AlertType.SosEmergency,
            Severity = AlertSeverity.Critical,
            Title = $"SOS EMERGENCY BEACON: {vehicle.VehicleNumber}",
            Description = $"Driver initiated immediate SOS panic beacon. Urgent fleet management attention required.",
            Latitude = vehicle.LastLatitude ?? 30.9010m,
            Longitude = vehicle.LastLongitude ?? 75.8573m,
            CreatedAt = DateTime.UtcNow,
            IsAcknowledged = false
        };

        await _context.Alerts.AddAsync(alert);
        await _context.SaveChangesAsync();

        // Broadcast critical SignalR alert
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
        });

        TempData["ErrorMessage"] = $"CRITICAL SOS ALERT TRIGGERED for vehicle {vehicle.VehicleNumber}!";
        return RedirectToAction(nameof(Index));
    }
}
