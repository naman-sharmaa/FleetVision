using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using FleetVision.Core.DTOs;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;
using FleetVision.Infrastructure.Data;

namespace FleetVision.Web.Controllers;

public class VehiclesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<VehiclesController> _logger;

    public VehiclesController(ApplicationDbContext context, ILogger<VehiclesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index(string? search, string? type, string? status, int page = 1)
    {
        ViewData["Title"] = "Vehicle Management";
        ViewData["Subtitle"] = "Register, monitor, and manage the fleet vehicles";

        var query = _context.Vehicles
            .AsNoTracking()
            .Include(v => v.AssignedDrivers).ThenInclude(d => d.User)
            .Include(v => v.SimulatorConfig)
            .Where(v => !v.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(v => v.VehicleNumber.ToLower().Contains(s) ||
                                     v.VehicleName.ToLower().Contains(s) ||
                                     v.RegistrationNumber.ToLower().Contains(s));
            ViewBag.CurrentSearch = search;
        }

        if (!string.IsNullOrWhiteSpace(type) && Enum.TryParse<VehicleType>(type, true, out var vt))
        {
            query = query.Where(v => v.VehicleType == vt);
            ViewBag.CurrentType = type;
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<VehicleStatus>(status, true, out var vs))
        {
            query = query.Where(v => v.Status == vs);
            ViewBag.CurrentStatus = status;
        }

        int pageSize = 10;
        var totalItems = await query.CountAsync();
        var vehicles = await query
            .OrderBy(v => v.VehicleNumber)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
        ViewBag.TotalItems = totalItems;

        return View(vehicles);
    }

    public async Task<IActionResult> Details(int id)
    {
        var vehicle = await _context.Vehicles
            .AsNoTracking()
            .Include(v => v.AssignedDrivers).ThenInclude(d => d.User)
            .Include(v => v.Locations.OrderByDescending(l => l.RecordedAt).Take(20))
            .Include(v => v.Trips.OrderByDescending(t => t.StartedAt).Take(10))
            .Include(v => v.Alerts.OrderByDescending(a => a.CreatedAt).Take(10))
            .Include(v => v.MaintenanceRecords.OrderByDescending(m => m.ServiceDate).Take(10))
            .Include(v => v.SimulatorConfig)
            .FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);

        if (vehicle == null) return NotFound();

        ViewData["Title"] = $"{vehicle.VehicleNumber} – {vehicle.VehicleName}";
        ViewData["Subtitle"] = $"Vehicle Specifications & Live Telemetry Details";
        return View(vehicle);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewData["Title"] = "Add New Vehicle";
        ViewData["Subtitle"] = "Register a new vehicle into the fleet database";

        var unassignedDrivers = await _context.Drivers
            .Include(d => d.User)
            .Where(d => d.AssignedVehicleId == null)
            .ToListAsync();

        ViewBag.Drivers = new SelectList(unassignedDrivers, "Id", "User.FullName");
        return View(new CreateVehicleDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateVehicleDto dto)
    {
        if (!ModelState.IsValid)
        {
            var unassignedDrivers = await _context.Drivers.Include(d => d.User).Where(d => d.AssignedVehicleId == null).ToListAsync();
            ViewBag.Drivers = new SelectList(unassignedDrivers, "Id", "User.FullName");
            return View(dto);
        }

        var exists = await _context.Vehicles.AnyAsync(v => v.VehicleNumber == dto.VehicleNumber);
        if (exists)
        {
            ModelState.AddModelError("VehicleNumber", "A vehicle with this number is already registered.");
            var unassignedDrivers = await _context.Drivers.Include(d => d.User).Where(d => d.AssignedVehicleId == null).ToListAsync();
            ViewBag.Drivers = new SelectList(unassignedDrivers, "Id", "User.FullName");
            return View(dto);
        }

        var vehicle = new Vehicle
        {
            VehicleNumber = dto.VehicleNumber,
            VehicleName = dto.VehicleName,
            VehicleType = dto.VehicleType,
            Model = dto.Model,
            Manufacturer = dto.Manufacturer,
            RegistrationNumber = dto.RegistrationNumber,
            FuelType = dto.FuelType,
            FuelCapacity = dto.FuelCapacity,
            CurrentFuelLevel = dto.FuelCapacity,
            MaximumSpeed = dto.MaximumSpeed,
            Status = VehicleStatus.Offline,
            CreatedAt = DateTime.UtcNow
        };

        await _context.Vehicles.AddAsync(vehicle);
        await _context.SaveChangesAsync();

        if (dto.AssignedDriverId.HasValue)
        {
            var driver = await _context.Drivers.FindAsync(dto.AssignedDriverId.Value);
            if (driver != null)
            {
                driver.AssignedVehicleId = vehicle.Id;
                await _context.SaveChangesAsync();
            }
        }

        var sim = new SimulatorConfiguration
        {
            VehicleId = vehicle.Id,
            IsEnabled = true,
            IsRunning = false,
            RouteId = 1,
            SimulationSpeedMultiplier = 2.0m,
            UpdateIntervalSeconds = 1.0m,
            LoopRoute = true,
            CreatedAt = DateTime.UtcNow
        };
        await _context.SimulatorConfigurations.AddAsync(sim);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Vehicle {vehicle.VehicleNumber} registered successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vehicle = await _context.Vehicles
            .Include(v => v.AssignedDrivers)
            .FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);

        if (vehicle == null) return NotFound();

        ViewData["Title"] = $"Edit {vehicle.VehicleNumber}";
        ViewData["Subtitle"] = "Modify vehicle specifications and driver assignment";

        var drivers = await _context.Drivers
            .Include(d => d.User)
            .Where(d => d.AssignedVehicleId == null || d.AssignedVehicleId == id)
            .ToListAsync();

        ViewBag.Drivers = new SelectList(drivers, "Id", "User.FullName", vehicle.AssignedDrivers.FirstOrDefault()?.Id);

        var dto = new UpdateVehicleDto
        {
            Id = vehicle.Id,
            VehicleName = vehicle.VehicleName,
            VehicleType = vehicle.VehicleType,
            Model = vehicle.Model,
            Manufacturer = vehicle.Manufacturer,
            FuelType = vehicle.FuelType,
            FuelCapacity = vehicle.FuelCapacity,
            CurrentFuelLevel = vehicle.CurrentFuelLevel,
            MaximumSpeed = vehicle.MaximumSpeed,
            HealthStatus = vehicle.HealthStatus,
            MaintenanceDueDate = vehicle.MaintenanceDueDate,
            AssignedDriverId = vehicle.AssignedDrivers.FirstOrDefault()?.Id
        };

        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateVehicleDto dto)
    {
        if (id != dto.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            var drivers = await _context.Drivers.Include(d => d.User).Where(d => d.AssignedVehicleId == null || d.AssignedVehicleId == id).ToListAsync();
            ViewBag.Drivers = new SelectList(drivers, "Id", "User.FullName", dto.AssignedDriverId);
            return View(dto);
        }

        var vehicle = await _context.Vehicles.Include(v => v.AssignedDrivers).FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);
        if (vehicle == null) return NotFound();

        vehicle.VehicleName = dto.VehicleName;
        vehicle.VehicleType = dto.VehicleType;
        vehicle.Model = dto.Model;
        vehicle.Manufacturer = dto.Manufacturer;
        vehicle.FuelType = dto.FuelType;
        vehicle.FuelCapacity = dto.FuelCapacity;
        vehicle.CurrentFuelLevel = dto.CurrentFuelLevel;
        vehicle.MaximumSpeed = dto.MaximumSpeed;
        vehicle.HealthStatus = dto.HealthStatus;
        vehicle.MaintenanceDueDate = dto.MaintenanceDueDate;
        vehicle.UpdatedAt = DateTime.UtcNow;

        var currentDriver = vehicle.AssignedDrivers.FirstOrDefault();
        if (currentDriver?.Id != dto.AssignedDriverId)
        {
            if (currentDriver != null) currentDriver.AssignedVehicleId = null;
            if (dto.AssignedDriverId.HasValue)
            {
                var newDriver = await _context.Drivers.FindAsync(dto.AssignedDriverId.Value);
                if (newDriver != null) newDriver.AssignedVehicleId = vehicle.Id;
            }
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Vehicle {vehicle.VehicleNumber} updated successfully.";
        return RedirectToAction(nameof(Details), new { id = vehicle.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var vehicle = await _context.Vehicles.FindAsync(id);
        if (vehicle == null || vehicle.IsDeleted) return NotFound();

        vehicle.IsDeleted = true;
        vehicle.Status = VehicleStatus.Offline;
        vehicle.UpdatedAt = DateTime.UtcNow;

        var sim = await _context.SimulatorConfigurations.FirstOrDefaultAsync(s => s.VehicleId == id);
        if (sim != null) sim.IsRunning = false;

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Vehicle {vehicle.VehicleNumber} archived successfully.";
        return RedirectToAction(nameof(Index));
    }
}
