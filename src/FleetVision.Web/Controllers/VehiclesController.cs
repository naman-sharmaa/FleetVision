using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using FleetVision.Application.Interfaces;
using FleetVision.Core.DTOs;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;

namespace FleetVision.Web.Controllers;

public class VehiclesController : Controller
{
    private readonly IFleetDataStore _store;
    private readonly IGpsSimulationManager _simulationManager;
    private readonly ILogger<VehiclesController> _logger;

    public VehiclesController(
        IFleetDataStore store,
        IGpsSimulationManager simulationManager,
        ILogger<VehiclesController> logger)
    {
        _store = store;
        _simulationManager = simulationManager;
        _logger = logger;
    }

    public async Task<IActionResult> Index(string? search, string? type, string? status, int page = 1)
    {
        ViewData["Title"] = "Vehicle Management";
        ViewData["Subtitle"] = "Register, monitor, and manage fleet vehicles";

        var list = await _store.GetVehiclesAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLowerInvariant();
            list = list.Where(v =>
                v.VehicleNumber.ToLowerInvariant().Contains(s) ||
                v.VehicleName.ToLowerInvariant().Contains(s) ||
                v.RegistrationNumber.ToLowerInvariant().Contains(s)).ToList();
            ViewBag.CurrentSearch = search;
        }

        if (!string.IsNullOrWhiteSpace(type) && Enum.TryParse<VehicleType>(type, true, out var vt))
        {
            list = list.Where(v => v.VehicleType == vt).ToList();
            ViewBag.CurrentType = type;
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<VehicleStatus>(status, true, out var vs))
        {
            list = list.Where(v => v.Status == vs).ToList();
            ViewBag.CurrentStatus = status;
        }

        int pageSize = 10;
        var totalItems = list.Count;
        var vehicles = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        ViewBag.TotalItems = totalItems;

        return View(vehicles);
    }

    public async Task<IActionResult> Details(int id)
    {
        var vehicle = await _store.GetVehicleByIdAsync(id, includeDetails: true);
        if (vehicle == null) return NotFound();

        ViewData["Title"] = $"{vehicle.VehicleNumber} – {vehicle.VehicleName}";
        ViewData["Subtitle"] = "Vehicle Specifications & Live Telemetry Details";
        return View(vehicle);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewData["Title"] = "Add New Vehicle";
        ViewData["Subtitle"] = "Register a new vehicle into the fleet database";

        var unassignedDrivers = await _store.GetUnassignedOrAssignedDriversAsync();
        ViewBag.Drivers = new SelectList(unassignedDrivers, "Id", "User.FullName");
        return View(new CreateVehicleDto());
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateVehicleDto dto)
    {
        dto.VehicleNumber = dto.VehicleNumber?.Trim().ToUpperInvariant() ?? string.Empty;
        dto.RegistrationNumber = dto.RegistrationNumber?.Trim().ToUpperInvariant() ?? string.Empty;
        dto.VehicleName = dto.VehicleName?.Trim() ?? string.Empty;

        if (!ModelState.IsValid)
        {
            var unassignedDrivers = await _store.GetUnassignedOrAssignedDriversAsync();
            ViewBag.Drivers = new SelectList(unassignedDrivers, "Id", "User.FullName");
            return View(dto);
        }

        if (await _store.VehicleExistsAsync(dto.VehicleNumber, dto.RegistrationNumber))
        {
            ModelState.AddModelError("VehicleNumber", "A vehicle with this vehicle number or registration number is already registered.");
            var unassignedDrivers = await _store.GetUnassignedOrAssignedDriversAsync();
            ViewBag.Drivers = new SelectList(unassignedDrivers, "Id", "User.FullName");
            return View(dto);
        }

        var vehicle = new Vehicle
        {
            VehicleNumber = dto.VehicleNumber,
            VehicleName = dto.VehicleName,
            VehicleType = dto.VehicleType,
            Model = dto.Model?.Trim() ?? string.Empty,
            Manufacturer = dto.Manufacturer?.Trim() ?? string.Empty,
            RegistrationNumber = dto.RegistrationNumber,
            FuelType = dto.FuelType,
            FuelCapacity = dto.FuelCapacity,
            CurrentFuelLevel = dto.FuelCapacity,
            MaximumSpeed = dto.MaximumSpeed,
            Status = VehicleStatus.Offline,
            LastLatitude = 30.9010m,
            LastLongitude = 75.8573m
        };

        await _store.CreateVehicleAsync(vehicle, dto.AssignedDriverId, dto.DefaultRouteId);
        await _simulationManager.InitializeFromDatabaseAsync();

        TempData["SuccessMessage"] = $"Vehicle {vehicle.VehicleNumber} registered successfully.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vehicle = await _store.GetVehicleByIdAsync(id);
        if (vehicle == null) return NotFound();

        ViewData["Title"] = $"Edit {vehicle.VehicleNumber}";
        ViewData["Subtitle"] = "Modify vehicle specifications and driver assignment";

        var drivers = await _store.GetUnassignedOrAssignedDriversAsync(id);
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

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateVehicleDto dto)
    {
        if (id != dto.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            var drivers = await _store.GetUnassignedOrAssignedDriversAsync(id);
            ViewBag.Drivers = new SelectList(drivers, "Id", "User.FullName", dto.AssignedDriverId);
            return View(dto);
        }

        var vehicle = await _store.GetVehicleByIdAsync(id);
        if (vehicle == null) return NotFound();

        vehicle.VehicleName = dto.VehicleName.Trim();
        vehicle.VehicleType = dto.VehicleType;
        vehicle.Model = dto.Model?.Trim() ?? string.Empty;
        vehicle.Manufacturer = dto.Manufacturer?.Trim() ?? string.Empty;
        vehicle.FuelType = dto.FuelType;
        vehicle.FuelCapacity = dto.FuelCapacity;
        vehicle.CurrentFuelLevel = dto.CurrentFuelLevel;
        vehicle.MaximumSpeed = dto.MaximumSpeed;
        vehicle.HealthStatus = dto.HealthStatus;
        vehicle.MaintenanceDueDate = dto.MaintenanceDueDate;

        await _store.UpdateVehicleAsync(vehicle, dto.AssignedDriverId);
        TempData["SuccessMessage"] = $"Vehicle {vehicle.VehicleNumber} updated successfully.";
        return RedirectToAction(nameof(Details), new { id = vehicle.Id });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var vehicle = await _store.GetVehicleByIdAsync(id);
        if (vehicle == null) return NotFound();

        await _store.SoftDeleteVehicleAsync(id);
        await _simulationManager.InitializeFromDatabaseAsync();

        TempData["SuccessMessage"] = $"Vehicle {vehicle.VehicleNumber} archived successfully.";
        return RedirectToAction(nameof(Index));
    }
}
