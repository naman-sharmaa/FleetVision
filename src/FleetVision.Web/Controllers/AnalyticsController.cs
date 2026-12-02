using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FleetVision.Application.Interfaces;
using FleetVision.Core.Enums;

namespace FleetVision.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AnalyticsController : Controller
{
    private readonly IFleetDataStore _store;

    public AnalyticsController(IFleetDataStore store)
    {
        _store = store;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Executive Fleet Analytics";
        ViewData["Subtitle"] = "Operational intelligence, fuel economics, driver performance, and fleet metrics";

        var vehicles = await _store.GetVehiclesAsync();
        var trips = await _store.GetTripsAsync(limit: 500);
        var alerts = await _store.GetAlertsAsync(limit: 500);

        var totalDistance = trips.Sum(t => t.TotalDistance);
        var totalFuel = trips.Sum(t => t.FuelConsumed);
        var estimatedFuelCost = totalFuel * 90.5m;
        var overspeedCount = alerts.Count(a => a.AlertType == AlertType.Overspeeding);

        ViewBag.TotalVehicles = vehicles.Count;
        ViewBag.ActiveVehicles = vehicles.Count(v => v.Status == VehicleStatus.Moving);
        ViewBag.TotalDistance = Math.Round(totalDistance, 1);
        ViewBag.TotalFuel = Math.Round(totalFuel, 1);
        ViewBag.EstimatedFuelCost = Math.Round(estimatedFuelCost, 0);
        ViewBag.OverspeedCount = overspeedCount;
        ViewBag.Vehicles = vehicles;
        ViewBag.Trips = trips;

        var alertStats = alerts.GroupBy(a => a.AlertType)
            .Select(g => new { Type = g.Key.ToString(), Count = g.Count() })
            .ToList();
        ViewBag.AlertStats = alertStats;

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv()
    {
        var trips = await _store.GetTripsAsync(limit: 1000);

        var csv = new StringBuilder();
        csv.AppendLine("TripId,VehicleNumber,DriverName,StartedAt,EndedAt,DistanceKm,AverageSpeedKmH,MaxSpeedKmH,FuelConsumedL,Status");

        foreach (var t in trips)
        {
            csv.AppendLine($"{t.Id},{t.Vehicle?.VehicleNumber},{t.Driver?.User?.FullName},{t.StartedAt:O},{t.EndedAt:O},{t.TotalDistance},{t.AverageSpeed},{t.MaximumSpeed},{t.FuelConsumed},{t.TripStatus}");
        }

        var bytes = Encoding.UTF8.GetBytes(csv.ToString());
        return File(bytes, "text/csv", $"FleetVision_Trip_Analytics_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv");
    }
}
