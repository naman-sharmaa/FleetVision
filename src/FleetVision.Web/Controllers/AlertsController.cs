using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using FleetVision.Application.Hubs;
using FleetVision.Application.Interfaces;
using FleetVision.Core.DTOs;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;

namespace FleetVision.Web.Controllers;

public class AlertsController : Controller
{
    private readonly IFleetDataStore _store;
    private readonly IHubContext<VehicleTrackingHub> _hubContext;

    public AlertsController(
        IFleetDataStore store,
        IHubContext<VehicleTrackingHub> hubContext)
    {
        _store = store;
        _hubContext = hubContext;
    }

    public async Task<IActionResult> Index(string? severity, int? vehicleId, bool? unackOnly)
    {
        ViewData["Title"] = "Smart Alert Center";
        ViewData["Subtitle"] = "Real-time incident response, overspeeding, geofence, and SOS monitoring";

        if (vehicleId.HasValue) ViewBag.CurrentVehicleId = vehicleId;
        if (!string.IsNullOrWhiteSpace(severity)) ViewBag.CurrentSeverity = severity;
        if (unackOnly == true) ViewBag.UnackOnly = true;

        var alerts = await _store.GetAlertsAsync(severity, vehicleId, unackOnly == true, limit: 100);
        ViewBag.Vehicles = await _store.GetVehiclesAsync();

        return View(alerts);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Acknowledge(long id)
    {
        var ok = await _store.AcknowledgeAlertAsync(id, User.Identity?.Name ?? "Administrator");
        if (!ok) return NotFound();

        TempData["SuccessMessage"] = $"Alert #{id} marked as acknowledged.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcknowledgeAll()
    {
        var count = await _store.AcknowledgeAllAlertsAsync(User.Identity?.Name ?? "Administrator");
        TempData["SuccessMessage"] = count > 0
            ? $"Marked {count} active alert(s) as acknowledged."
            : "All alerts are already acknowledged.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TriggerSos(int vehicleId)
    {
        var vehicle = await _store.GetVehicleByIdAsync(vehicleId);
        if (vehicle == null) return NotFound();

        var alert = new Alert
        {
            VehicleId = vehicle.Id,
            AlertType = AlertType.SosEmergency,
            Severity = AlertSeverity.Critical,
            Title = $"SOS EMERGENCY BEACON: {vehicle.VehicleNumber}",
            Description = "Driver initiated immediate SOS panic beacon. Urgent fleet management attention required.",
            Latitude = vehicle.LastLatitude ?? 30.9010m,
            Longitude = vehicle.LastLongitude ?? 75.8573m,
            CreatedAt = DateTime.UtcNow,
            IsAcknowledged = false
        };

        await _store.CreateAlertAsync(alert);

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
