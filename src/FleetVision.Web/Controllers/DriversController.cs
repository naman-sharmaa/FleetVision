using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;
using FleetVision.Infrastructure.Data;

namespace FleetVision.Web.Controllers;

public class DriversController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DriversController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? search, string? status)
    {
        ViewData["Title"] = "Driver Management";
        ViewData["Subtitle"] = "Manage fleet operators, assignments, and driving compliance";

        var query = _context.Drivers
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.AssignedVehicle)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(d => (d.User != null && d.User.FullName.ToLower().Contains(s)) ||
                                     d.LicenseNumber.ToLower().Contains(s) ||
                                     d.PhoneNumber.Contains(s));
            ViewBag.CurrentSearch = search;
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<EmploymentStatus>(status, true, out var st))
        {
            query = query.Where(d => d.EmploymentStatus == st);
            ViewBag.CurrentStatus = status;
        }

        var drivers = await query.OrderBy(d => d.User != null ? d.User.FullName : "").ToListAsync();
        return View(drivers);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewData["Title"] = "Register Driver";
        ViewData["Subtitle"] = "Add a new driver and create their fleet account";

        var vehicles = await _context.Vehicles.Where(v => !v.IsDeleted).ToListAsync();
        ViewBag.Vehicles = new SelectList(vehicles, "Id", "VehicleNumber");

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string fullName, string email, string password, string licenseNumber, string phoneNumber, int? assignedVehicleId)
    {
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(licenseNumber))
        {
            ModelState.AddModelError("", "Name, Email, and License Number are required.");
            var vehicles = await _context.Vehicles.Where(v => !v.IsDeleted).ToListAsync();
            ViewBag.Vehicles = new SelectList(vehicles, "Id", "VehicleNumber", assignedVehicleId);
            return View();
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, string.IsNullOrWhiteSpace(password) ? "Driver@123456" : password);
        if (result.Succeeded)
        {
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
            await _context.Drivers.AddAsync(driver);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Driver {fullName} registered successfully.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var err in result.Errors)
        {
            ModelState.AddModelError("", err.Description);
        }

        var vehList = await _context.Vehicles.Where(v => !v.IsDeleted).ToListAsync();
        ViewBag.Vehicles = new SelectList(vehList, "Id", "VehicleNumber", assignedVehicleId);
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var driver = await _context.Drivers.Include(d => d.User).Include(d => d.AssignedVehicle).FirstOrDefaultAsync(d => d.Id == id);
        if (driver == null) return NotFound();

        ViewData["Title"] = $"Edit Driver {driver.User?.FullName}";
        ViewData["Subtitle"] = "Update driver license, contact info, and vehicle assignment";

        var vehicles = await _context.Vehicles.Where(v => !v.IsDeleted).ToListAsync();
        ViewBag.Vehicles = new SelectList(vehicles, "Id", "VehicleNumber", driver.AssignedVehicleId);

        return View(driver);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string fullName, string phoneNumber, string licenseNumber, DateTime licenseExpiry, EmploymentStatus employmentStatus, int? assignedVehicleId)
    {
        var driver = await _context.Drivers.Include(d => d.User).FirstOrDefaultAsync(d => d.Id == id);
        if (driver == null) return NotFound();

        if (driver.User != null)
        {
            driver.User.FullName = fullName;
        }

        driver.PhoneNumber = phoneNumber;
        driver.LicenseNumber = licenseNumber;
        driver.LicenseExpiry = licenseExpiry;
        driver.EmploymentStatus = employmentStatus;
        driver.AssignedVehicleId = assignedVehicleId;

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Driver profile updated successfully.";
        return RedirectToAction(nameof(Index));
    }
}
