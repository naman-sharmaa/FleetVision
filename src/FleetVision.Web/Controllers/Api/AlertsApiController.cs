using Microsoft.AspNetCore.Mvc;
using FleetVision.Application.Interfaces;
using FleetVision.Core.DTOs;
using FleetVision.Core.Entities;

namespace FleetVision.Web.Controllers.Api;

[ApiController]
[Route("api/alerts")]
public class AlertsApiController : ControllerBase
{
    private readonly IFleetDataStore _store;

    public AlertsApiController(IFleetDataStore store)
    {
        _store = store;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AlertDto>>> GetAlerts([FromQuery] string? severity, [FromQuery] int? vehicleId, [FromQuery] int limit = 50)
    {
        var list = await _store.GetAlertsAsync(severity, vehicleId, unackOnly: false, limit: limit);
        return Ok(list.Select(ToDto).ToList());
    }

    [HttpGet("active")]
    public async Task<ActionResult<object>> GetActiveAlerts()
    {
        var count = await _store.GetActiveAlertsCountAsync();
        var recent = await _store.GetAlertsAsync(unackOnly: true, limit: 8);
        return Ok(new
        {
            count,
            alerts = recent.Select(ToDto).ToList()
        });
    }

    [HttpPut("{id}/acknowledge")]
    public async Task<IActionResult> AcknowledgeAlert(long id)
    {
        var ok = await _store.AcknowledgeAlertAsync(id, User.Identity?.Name ?? "Administrator");
        if (!ok) return NotFound();
        return Ok(new { success = true, message = "Alert acknowledged." });
    }

    [HttpPut("acknowledge-all")]
    public async Task<IActionResult> AcknowledgeAll()
    {
        var count = await _store.AcknowledgeAllAlertsAsync(User.Identity?.Name ?? "Administrator");
        return Ok(new { success = true, acknowledgedCount = count });
    }

    private static AlertDto ToDto(Alert a) => new()
    {
        Id = a.Id,
        VehicleId = a.VehicleId,
        VehicleNumber = a.Vehicle != null ? a.Vehicle.VehicleNumber : "",
        VehicleName = a.Vehicle != null ? a.Vehicle.VehicleName : "",
        AlertType = a.AlertType,
        Severity = a.Severity,
        Title = a.Title,
        Description = a.Description,
        Latitude = a.Latitude,
        Longitude = a.Longitude,
        CreatedAt = a.CreatedAt,
        IsAcknowledged = a.IsAcknowledged,
        AcknowledgedBy = a.AcknowledgedBy,
        AcknowledgedAt = a.AcknowledgedAt
    };
}
