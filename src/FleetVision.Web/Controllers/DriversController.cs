using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using FleetVision.Application.Interfaces;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;

namespace FleetVision.Web.Controllers;

[Authorize(Roles = "Admin")]
public class DriversController : Controller
{
    private readonly IFleetDataStore _store;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public DriversController(
        IFleetDataStore store,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _store = store;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<IActionResult> Index(string? search, string? status)
    {
        ViewData["Title"] = "Driver Management";
        ViewData["Subtitle"] = "Manage fleet operators, assignments, and driving compliance";

        var drivers = await _store.GetDriversAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLowerInvariant();
            drivers = drivers.Where(d =>
                (d.User != null && d.User.FullName.ToLowerInvariant().Contains(s)) ||
                d.LicenseNumber.ToLowerInvariant().Contains(s) ||
                d.PhoneNumber.Contains(s, StringComparison.OrdinalIgnoreCase)).ToList();
            ViewBag.CurrentSearch = search;
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<EmploymentStatus>(status, true, out var st))
        {
            drivers = drivers.Where(d => d.EmploymentStatus == st).ToList();
            ViewBag.CurrentStatus = status;
        }

        return View(drivers);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewData["Title"] = "Register Driver";
        ViewData["Subtitle"] = "Add a new driver and create their fleet account";

        var vehicles = await _store.GetVehiclesAsync();
        ViewBag.Vehicles = new SelectList(vehicles, "Id", "VehicleNumber");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string fullName, string email, string? password, string licenseNumber, string phoneNumber, int? assignedVehicleId)
    {
        fullName = fullName?.Trim() ?? string.Empty;
        email = email?.Trim() ?? string.Empty;
        licenseNumber = licenseNumber?.Trim().ToUpperInvariant() ?? string.Empty;
        phoneNumber = phoneNumber?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(licenseNumber))
        {
            ModelState.AddModelError("", "Name, Email, and License Number are required.");
        }

        if (!string.IsNullOrWhiteSpace(email) && await _userManager.FindByEmailAsync(email) != null)
        {
            ModelState.AddModelError("", "An account with this email address already exists.");
        }

        if (!string.IsNullOrWhiteSpace(licenseNumber) && await _store.DriverLicenseExistsAsync(licenseNumber))
        {
            ModelState.AddModelError("", $"A driver with license number {licenseNumber} is already registered.");
        }

        if (!ModelState.IsValid)
        {
            var vehicles = await _store.GetVehiclesAsync();
            ViewBag.Vehicles = new SelectList(vehicles, "Id", "VehicleNumber", assignedVehicleId);
            return View();
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            PhoneNumber = phoneNumber,
            EmailConfirmed = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, string.IsNullOrWhiteSpace(password) ? "Driver@123456" : password);
        if (result.Succeeded)
        {
            if (!await _roleManager.RoleExistsAsync("Driver"))
            {
                await _roleManager.CreateAsync(new IdentityRole("Driver"));
            }
            await _userManager.AddToRoleAsync(user, "Driver");

            var driver = new Driver
            {
                UserId = user.Id,
                LicenseNumber = licenseNumber,
                LicenseExpiry = DateTime.UtcNow.AddYears(3),
                PhoneNumber = phoneNumber,
                EmploymentStatus = EmploymentStatus.Active,
                AssignedVehicleId = assignedVehicleId,
                CreatedAt = DateTime.UtcNow
            };
            await _store.CreateDriverAsync(driver);

            TempData["SuccessMessage"] = $"Driver {fullName} registered successfully.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var err in result.Errors)
        {
            ModelState.AddModelError("", err.Description);
        }

        var vehList = await _store.GetVehiclesAsync();
        ViewBag.Vehicles = new SelectList(vehList, "Id", "VehicleNumber", assignedVehicleId);
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var driver = await _store.GetDriverByIdAsync(id);
        if (driver == null) return NotFound();

        ViewData["Title"] = $"Edit Driver {driver.User?.FullName}";
        ViewData["Subtitle"] = "Update driver license, contact info, and vehicle assignment";

        var vehicles = await _store.GetVehiclesAsync();
        ViewBag.Vehicles = new SelectList(vehicles, "Id", "VehicleNumber", driver.AssignedVehicleId);
        return View(driver);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string fullName, string phoneNumber, string licenseNumber, DateTime licenseExpiry, EmploymentStatus employmentStatus, int? assignedVehicleId)
    {
        var driver = await _store.GetDriverByIdAsync(id);
        if (driver == null) return NotFound();

        licenseNumber = licenseNumber?.Trim().ToUpperInvariant() ?? driver.LicenseNumber;
        if (await _store.DriverLicenseExistsAsync(licenseNumber, id))
        {
            TempData["ErrorMessage"] = $"License number {licenseNumber} is already assigned to another driver.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        if (driver.User != null)
        {
            driver.User.FullName = fullName.Trim();
            driver.User.PhoneNumber = phoneNumber.Trim();
            await _userManager.UpdateAsync(driver.User);
        }

        driver.PhoneNumber = phoneNumber.Trim();
        driver.LicenseNumber = licenseNumber;
        driver.LicenseExpiry = licenseExpiry;
        driver.EmploymentStatus = employmentStatus;
        driver.AssignedVehicleId = assignedVehicleId;

        await _store.UpdateDriverAsync(driver);
        TempData["SuccessMessage"] = "Driver profile updated successfully.";
        return RedirectToAction(nameof(Index));
    }
}
