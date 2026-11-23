using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FleetVision.Core.DTOs;
using FleetVision.Infrastructure.Data;

namespace FleetVision.Web.Controllers.Api;

[ApiController]
[Route("api/alerts")]
public class AlertsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public AlertsApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AlertDto>>> GetAlerts([FromQuery] string? severity, [FromQuery] int? vehicleId, [FromQuery] int limit = 50)
    {
        var query = _context.Alerts
            .AsNoTracking()
            .Include(a => a.Vehicle)
            .AsQueryable();

        if (vehicleId.HasValue)
        {
            query = query.Where(a => a.VehicleId == vehicleId.Value);
        }

        if (!string.IsNullOrWhiteSpace(severity) && Enum.TryParse<Core.Enums.AlertSeverity>(severity, true, out var sev))
        {
            query = query.Where(a => a.Severity == sev);
        }

        var list = await query
            .OrderByDescending(a => a.CreatedAt)
            .Take(limit)
            .Select(a => new AlertDto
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
            })
            .ToListAsync();

        return Ok(list);
    }

    [HttpGet("active")]
    public async Task<ActionResult<IEnumerable<AlertDto>>> GetActiveAlerts()
    {
        var list = await _context.Alerts
            .AsNoTracking()
            .Include(a => a.Vehicle)
            .Where(a => !a.IsAcknowledged)
            .OrderByDescending(a => a.CreatedAt)
            .Take(30)
            .Select(a => new AlertDto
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
                IsAcknowledged = a.IsAcknowledged
            })
            .ToListAsync();

        return Ok(list);
    }

    [HttpPut("{id}/acknowledge")]
    public async Task<IActionResult> AcknowledgeAlert(long id)
    {
        var alert = await _context.Alerts.FindAsync(id);
        if (alert == null) return NotFound();

        alert.IsAcknowledged = true;
        alert.AcknowledgedBy = User.Identity?.Name ?? "Administrator";
        alert.AcknowledgedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(new { success = true, message = "Alert acknowledged." });
    }
}
