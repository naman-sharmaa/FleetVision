using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FleetVision.Application.Interfaces;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;

namespace FleetVision.Web.Controllers;

[Authorize(Roles = "Admin")]
public class MaintenanceController : Controller
{
    private readonly IFleetDataStore _store;

    public MaintenanceController(IFleetDataStore store)
    {
        _store = store;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Fleet Maintenance & Health";
        ViewData["Subtitle"] = "Service scheduling, repair logs, preventive upkeep, and vehicle health";

        var records = await _store.GetMaintenanceRecordsAsync();
        ViewBag.Vehicles = await _store.GetVehiclesAsync();

        return View(records);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int vehicleId, string maintenanceType, string description, decimal cost, DateTime serviceDate, DateTime? nextServiceDate, decimal odometerReading, MaintenanceStatus status)
    {
        if (string.IsNullOrWhiteSpace(maintenanceType))
        {
            TempData["ErrorMessage"] = "Maintenance type is required.";
            return RedirectToAction(nameof(Index));
        }

        var record = new MaintenanceRecord
        {
            VehicleId = vehicleId,
            MaintenanceType = maintenanceType.Trim(),
            Description = description?.Trim() ?? "",
            Cost = cost,
            ServiceDate = serviceDate,
            NextServiceDate = nextServiceDate,
            OdometerReading = odometerReading,
            Status = status
        };

        await _store.CreateMaintenanceRecordAsync(record);
        TempData["SuccessMessage"] = "Maintenance record saved successfully.";
        return RedirectToAction(nameof(Index));
    }
}
