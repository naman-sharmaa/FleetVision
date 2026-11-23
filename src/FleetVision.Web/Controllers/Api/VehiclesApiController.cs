using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FleetVision.Core.DTOs;
using FleetVision.Core.Entities;
using FleetVision.Infrastructure.Data;

namespace FleetVision.Web.Controllers.Api;

[ApiController]
[Route("api/vehicles")]
public class VehiclesApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<VehiclesApiController> _logger;

    public VehiclesApiController(ApplicationDbContext context, ILogger<VehiclesApiController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<VehicleDto>>> GetVehicles([FromQuery] string? search, [FromQuery] string? status)
    {
        var query = _context.Vehicles
            .AsNoTracking()
            .Include(v => v.AssignedDrivers).ThenInclude(d => d.User)
            .Include(v => v.SimulatorConfig)
            .Where(v => !v.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(v => v.VehicleNumber.ToLower().Contains(s) ||
                                     v.VehicleName.ToLower().Contains(s) ||
                                     v.RegistrationNumber.ToLower().Contains(s));
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<Core.Enums.VehicleStatus>(status, true, out var st))
        {
            query = query.Where(v => v.Status == st);
        }

        var list = await query.OrderBy(v => v.VehicleNumber).ToListAsync();
        var dtos = list.Select(v => new VehicleDto
        {
            Id = v.Id,
            VehicleNumber = v.VehicleNumber,
            VehicleName = v.VehicleName,
            VehicleType = v.VehicleType,
            Model = v.Model,
            Manufacturer = v.Manufacturer,
            RegistrationNumber = v.RegistrationNumber,
            FuelType = v.FuelType,
            FuelCapacity = v.FuelCapacity,
            CurrentFuelLevel = v.CurrentFuelLevel,
            MaximumSpeed = v.MaximumSpeed,
            Status = v.Status,
            LastLatitude = v.LastLatitude,
            LastLongitude = v.LastLongitude,
            LastKnownSpeed = v.LastKnownSpeed,
            LastHeading = v.LastHeading,
            LastTelemetryAt = v.LastTelemetryAt,
            HealthStatus = v.HealthStatus,
            MaintenanceDueDate = v.MaintenanceDueDate,
            AssignedDriverName = v.AssignedDrivers.FirstOrDefault()?.User?.FullName,
            AssignedDriverId = v.AssignedDrivers.FirstOrDefault()?.Id,
            IsSimulationRunning = v.SimulatorConfig?.IsRunning ?? false
        }).ToList();

        return Ok(dtos);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<VehicleDto>> GetVehicle(int id)
    {
        var v = await _context.Vehicles
            .AsNoTracking()
            .Include(v => v.AssignedDrivers).ThenInclude(d => d.User)
            .Include(v => v.SimulatorConfig)
            .FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);

        if (v == null) return NotFound(new { message = $"Vehicle with ID {id} not found." });

        return Ok(new VehicleDto
        {
            Id = v.Id,
            VehicleNumber = v.VehicleNumber,
            VehicleName = v.VehicleName,
            VehicleType = v.VehicleType,
            Model = v.Model,
            Manufacturer = v.Manufacturer,
            RegistrationNumber = v.RegistrationNumber,
            FuelType = v.FuelType,
            FuelCapacity = v.FuelCapacity,
            CurrentFuelLevel = v.CurrentFuelLevel,
            MaximumSpeed = v.MaximumSpeed,
            Status = v.Status,
            LastLatitude = v.LastLatitude,
            LastLongitude = v.LastLongitude,
            LastKnownSpeed = v.LastKnownSpeed,
            LastHeading = v.LastHeading,
            LastTelemetryAt = v.LastTelemetryAt,
            HealthStatus = v.HealthStatus,
            MaintenanceDueDate = v.MaintenanceDueDate,
            AssignedDriverName = v.AssignedDrivers.FirstOrDefault()?.User?.FullName,
            AssignedDriverId = v.AssignedDrivers.FirstOrDefault()?.Id,
            IsSimulationRunning = v.SimulatorConfig?.IsRunning ?? false
        });
    }

    [HttpPost]
    public async Task<ActionResult<VehicleDto>> CreateVehicle([FromBody] CreateVehicleDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var exists = await _context.Vehicles.AnyAsync(v => v.VehicleNumber == dto.VehicleNumber);
        if (exists) return Conflict(new { message = $"Vehicle with number {dto.VehicleNumber} already exists." });

        var vehicle = new Vehicle
        {
            VehicleNumber = dto.VehicleNumber,
            VehicleName = dto.VehicleName,
            VehicleType = dto.VehicleType,
            Model = dto.Model,
            Manufacturer = dto.Manufacturer,
            RegistrationNumber = dto.RegistrationNumber,
            FuelType = dto.FuelType,
            FuelCapacity = dto.FuelCapacity,
            CurrentFuelLevel = dto.FuelCapacity,
            MaximumSpeed = dto.MaximumSpeed,
            Status = Core.Enums.VehicleStatus.Offline,
            CreatedAt = DateTime.UtcNow
        };

        await _context.Vehicles.AddAsync(vehicle);
        await _context.SaveChangesAsync();

        // Assign driver if specified
        if (dto.AssignedDriverId.HasValue)
        {
            var driver = await _context.Drivers.FindAsync(dto.AssignedDriverId.Value);
            if (driver != null)
            {
                driver.AssignedVehicleId = vehicle.Id;
                await _context.SaveChangesAsync();
            }
        }

        // Create default simulator config
        var simConfig = new SimulatorConfiguration
        {
            VehicleId = vehicle.Id,
            IsEnabled = true,
            IsRunning = false,
            RouteId = dto.DefaultRouteId ?? 1,
            SimulationSpeedMultiplier = 2.0m,
            UpdateIntervalSeconds = 1.0m,
            LoopRoute = true,
            CreatedAt = DateTime.UtcNow
        };
        await _context.SimulatorConfigurations.AddAsync(simConfig);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetVehicle), new { id = vehicle.Id }, new VehicleDto
        {
            Id = vehicle.Id,
            VehicleNumber = vehicle.VehicleNumber,
            VehicleName = vehicle.VehicleName,
            VehicleType = vehicle.VehicleType,
            Model = vehicle.Model,
            Manufacturer = vehicle.Manufacturer,
            RegistrationNumber = vehicle.RegistrationNumber,
            FuelType = vehicle.FuelType,
            FuelCapacity = vehicle.FuelCapacity,
            CurrentFuelLevel = vehicle.CurrentFuelLevel,
            MaximumSpeed = vehicle.MaximumSpeed,
            Status = vehicle.Status,
            HealthStatus = vehicle.HealthStatus
        });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateVehicle(int id, [FromBody] UpdateVehicleDto dto)
    {
        if (id != dto.Id) return BadRequest(new { message = "ID in route does not match body." });

        var vehicle = await _context.Vehicles.Include(v => v.AssignedDrivers).FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted);
        if (vehicle == null) return NotFound();

        vehicle.VehicleName = dto.VehicleName;
        vehicle.VehicleType = dto.VehicleType;
        vehicle.Model = dto.Model;
        vehicle.Manufacturer = dto.Manufacturer;
        vehicle.FuelType = dto.FuelType;
        vehicle.FuelCapacity = dto.FuelCapacity;
        vehicle.CurrentFuelLevel = dto.CurrentFuelLevel;
        vehicle.MaximumSpeed = dto.MaximumSpeed;
        vehicle.HealthStatus = dto.HealthStatus;
        vehicle.MaintenanceDueDate = dto.MaintenanceDueDate;
        vehicle.UpdatedAt = DateTime.UtcNow;

        // Update driver assignment
        var currentDriver = vehicle.AssignedDrivers.FirstOrDefault();
        if (currentDriver?.Id != dto.AssignedDriverId)
        {
            if (currentDriver != null) currentDriver.AssignedVehicleId = null;
            if (dto.AssignedDriverId.HasValue)
            {
                var newDriver = await _context.Drivers.FindAsync(dto.AssignedDriverId.Value);
                if (newDriver != null) newDriver.AssignedVehicleId = vehicle.Id;
            }
        }

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteVehicle(int id)
    {
        var vehicle = await _context.Vehicles.FindAsync(id);
        if (vehicle == null || vehicle.IsDeleted) return NotFound();

        // Soft delete to protect telemetry & trip history
        vehicle.IsDeleted = true;
        vehicle.Status = Core.Enums.VehicleStatus.Offline;
        vehicle.UpdatedAt = DateTime.UtcNow;

        var sim = await _context.SimulatorConfigurations.FirstOrDefaultAsync(s => s.VehicleId == id);
        if (sim != null) sim.IsRunning = false;

        await _context.SaveChangesAsync();
        return NoContent();
    }
}
