using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetVision.Web.Controllers;

public class TrackingController : Controller
{
    public IActionResult Index([FromQuery] int? vehicleId)
    {
        ViewData["Title"] = "Real-Time Vehicle Tracking";
        ViewData["Subtitle"] = "Interactive GPS telemetry monitoring with live SignalR stream";
        ViewBag.InitialVehicleId = vehicleId;
        return View();
    }
}
