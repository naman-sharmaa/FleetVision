using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FleetVision.Core.DTOs;
using FleetVision.Core.Entities;
using FleetVision.Infrastructure.Data;

namespace FleetVision.Web.Controllers.Api;

[ApiController]
[Route("api/geofences")]
public class GeofencesApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public GeofencesApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GeofenceDto>>> GetGeofences()
    {
        var list = await _context.Geofences
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .Select(g => new GeofenceDto
            {
                Id = g.Id,
                Name = g.Name,
                Description = g.Description,
                ShapeType = g.ShapeType,
                GeofenceType = g.GeofenceType,
                CenterLatitude = g.CenterLatitude,
                CenterLongitude = g.CenterLongitude,
                Radius = g.Radius,
                PolygonCoordinates = g.PolygonCoordinates,
                IsActive = g.IsActive,
                CreatedAt = g.CreatedAt
            })
            .ToListAsync();

        return Ok(list);
    }

    [HttpPost]
    public async Task<ActionResult<GeofenceDto>> CreateGeofence([FromBody] GeofenceDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) return BadRequest(new { message = "Name is required." });

        var geofence = new Geofence
        {
            Name = dto.Name,
            Description = dto.Description,
            ShapeType = dto.ShapeType,
            GeofenceType = dto.GeofenceType,
            CenterLatitude = dto.CenterLatitude,
            CenterLongitude = dto.CenterLongitude,
            Radius = dto.Radius,
            PolygonCoordinates = dto.PolygonCoordinates,
            IsActive = dto.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        await _context.Geofences.AddAsync(geofence);
        await _context.SaveChangesAsync();

        dto.Id = geofence.Id;
        dto.CreatedAt = geofence.CreatedAt;
        return CreatedAtAction(nameof(GetGeofences), new { id = geofence.Id }, dto);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateGeofence(int id, [FromBody] GeofenceDto dto)
    {
        var geofence = await _context.Geofences.FindAsync(id);
        if (geofence == null) return NotFound();

        geofence.Name = dto.Name;
        geofence.Description = dto.Description;
        geofence.ShapeType = dto.ShapeType;
        geofence.GeofenceType = dto.GeofenceType;
        geofence.CenterLatitude = dto.CenterLatitude;
        geofence.CenterLongitude = dto.CenterLongitude;
        geofence.Radius = dto.Radius;
        geofence.PolygonCoordinates = dto.PolygonCoordinates;
        geofence.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteGeofence(int id)
    {
        var geofence = await _context.Geofences.FindAsync(id);
        if (geofence == null) return NotFound();

        _context.Geofences.Remove(geofence);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
