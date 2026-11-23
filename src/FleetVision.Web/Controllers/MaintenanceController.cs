using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;
using FleetVision.Infrastructure.Data;

namespace FleetVision.Web.Controllers;

public class MaintenanceController : Controller
{
    private readonly ApplicationDbContext _context;

    public MaintenanceController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Fleet Maintenance & Health";
        ViewData["Subtitle"] = "Service scheduling, repair logs, preventive upkeep, and vehicle health";

        var records = await _context.MaintenanceRecords
            .AsNoTracking()
            .Include(m => m.Vehicle)
            .OrderByDescending(m => m.ServiceDate)
            .ToListAsync();

        var vehicles = await _context.Vehicles.Where(v => !v.IsDeleted).ToListAsync();
        ViewBag.Vehicles = vehicles;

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
            MaintenanceType = maintenanceType,
            Description = description ?? "",
            Cost = cost,
            ServiceDate = serviceDate,
            NextServiceDate = nextServiceDate,
            OdometerReading = odometerReading,
            Status = status
        };

        await _context.MaintenanceRecords.AddAsync(record);

        // Update vehicle maintenance due date and health status
        var vehicle = await _context.Vehicles.FindAsync(vehicleId);
        if (vehicle != null)
        {
            if (nextServiceDate.HasValue) vehicle.MaintenanceDueDate = nextServiceDate;
            vehicle.HealthStatus = status == MaintenanceStatus.Completed ? "Good" : "Needs Service";
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Maintenance record saved successfully.";
        return RedirectToAction(nameof(Index));
    }
}
