using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FleetVision.Application.Interfaces;

namespace FleetVision.Web.Controllers;

[Authorize(Roles = "Admin")]
public class SimulatorController : Controller
{
    private readonly IGpsSimulationManager _simulationManager;
    private readonly IFleetDataStore _store;

    public SimulatorController(
        IGpsSimulationManager simulationManager,
        IFleetDataStore store)
    {
        _simulationManager = simulationManager;
        _store = store;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "GPS Telemetry Simulation Console";
        ViewData["Subtitle"] = "Backend-driven road route simulation along OpenStreetMap corridors";

        var status = await _simulationManager.GetStatusAsync();
        ViewBag.SavedRoutes = await _store.GetSavedRoutesAsync();

        return View(status);
    }
}
