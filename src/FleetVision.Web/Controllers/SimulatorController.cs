using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FleetVision.Application.Interfaces;
using FleetVision.Infrastructure.Data;

namespace FleetVision.Web.Controllers;

public class SimulatorController : Controller
{
    private readonly IGpsSimulationManager _simulationManager;
    private readonly ApplicationDbContext _context;

    public SimulatorController(
        IGpsSimulationManager simulationManager,
        ApplicationDbContext context)
    {
        _simulationManager = simulationManager;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "GPS Telemetry Simulation Console";
        ViewData["Subtitle"] = "Backend-driven road route simulation along OpenStreetMap corridors";

        var status = await _simulationManager.GetStatusAsync();
        var routes = await _context.SavedRoutes.AsNoTracking().ToListAsync();
        ViewBag.SavedRoutes = routes;

        return View(status);
    }
}
