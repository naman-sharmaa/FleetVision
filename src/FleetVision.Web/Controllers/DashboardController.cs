using Microsoft.AspNetCore.Mvc;
using FleetVision.Application.Interfaces;

namespace FleetVision.Web.Controllers;

public class DashboardController : Controller
{
    private readonly IFleetDataStore _store;
    private readonly ITelemetryProcessingService _telemetryService;

    public DashboardController(
        IFleetDataStore store,
        ITelemetryProcessingService telemetryService)
    {
        _store = store;
        _telemetryService = telemetryService;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Fleet Command Dashboard";
        ViewData["Subtitle"] = "Real-time telemetry, vehicle status, and fleet KPIs";

        var stats = await _telemetryService.GetFleetStatsAsync();
        ViewBag.Stats = stats;

        ViewBag.RecentAlerts = await _store.GetAlertsAsync(unackOnly: true, limit: 5);
        ViewBag.RecentTrips = await _store.GetTripsAsync(limit: 5);

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View();
    }
}
