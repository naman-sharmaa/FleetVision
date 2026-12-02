using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using FleetVision.Application.Hubs;
using FleetVision.Application.Interfaces;
using FleetVision.Core.DTOs;

namespace FleetVision.Web.Controllers.Api;

[ApiController]
[Route("api/simulator")]
public class SimulatorApiController : ControllerBase
{
    private readonly IGpsSimulationManager _simulationManager;
    private readonly IHubContext<VehicleTrackingHub> _hubContext;

    public SimulatorApiController(
        IGpsSimulationManager simulationManager,
        IHubContext<VehicleTrackingHub> hubContext)
    {
        _simulationManager = simulationManager;
        _hubContext = hubContext;
    }

    [HttpGet("status")]
    public async Task<ActionResult<SimulatorStatusDto>> GetStatus()
    {
        var status = await _simulationManager.GetStatusAsync();
        return Ok(status);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("start/{vehicleId}")]
    public async Task<IActionResult> StartVehicle(int vehicleId)
    {
        var success = await _simulationManager.StartVehicleSimulationAsync(vehicleId);
        if (!success) return NotFound(new { message = $"Vehicle {vehicleId} simulator configuration not found." });

        await _hubContext.Clients.All.SendAsync("SimulatorStatusChanged", new { vehicleId, isRunning = true });
        return Ok(new { success = true, message = $"Vehicle {vehicleId} simulation started." });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("pause/{vehicleId}")]
    public async Task<IActionResult> PauseVehicle(int vehicleId)
    {
        var success = await _simulationManager.PauseVehicleSimulationAsync(vehicleId);
        if (!success) return NotFound();

        await _hubContext.Clients.All.SendAsync("SimulatorStatusChanged", new { vehicleId, isRunning = false });
        return Ok(new { success = true, message = $"Vehicle {vehicleId} simulation paused." });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("resume/{vehicleId}")]
    public async Task<IActionResult> ResumeVehicle(int vehicleId)
    {
        var success = await _simulationManager.ResumeVehicleSimulationAsync(vehicleId);
        if (!success) return NotFound();

        await _hubContext.Clients.All.SendAsync("SimulatorStatusChanged", new { vehicleId, isRunning = true });
        return Ok(new { success = true, message = $"Vehicle {vehicleId} simulation resumed." });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("stop/{vehicleId}")]
    public async Task<IActionResult> StopVehicle(int vehicleId)
    {
        var success = await _simulationManager.StopVehicleSimulationAsync(vehicleId);
        if (!success) return NotFound();

        await _hubContext.Clients.All.SendAsync("SimulatorStatusChanged", new { vehicleId, isRunning = false, stopped = true });
        return Ok(new { success = true, message = $"Vehicle {vehicleId} simulation stopped." });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("start-all")]
    public async Task<IActionResult> StartAll()
    {
        await _simulationManager.StartAllAsync();
        await _hubContext.Clients.All.SendAsync("SimulatorStatusChanged", new { allRunning = true });
        return Ok(new { success = true, message = "All vehicle simulations started." });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("stop-all")]
    public async Task<IActionResult> StopAll()
    {
        await _simulationManager.StopAllAsync();
        await _hubContext.Clients.All.SendAsync("SimulatorStatusChanged", new { allRunning = false });
        return Ok(new { success = true, message = "All vehicle simulations stopped." });
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("configure")]
    public async Task<IActionResult> Configure([FromBody] SimulatorControlDto control)
    {
        if (control.SpeedMultiplier.HasValue)
        {
            await _simulationManager.SetSpeedMultiplierAsync(control.VehicleId, control.SpeedMultiplier.Value);
        }

        return Ok(new { success = true, message = "Simulation configured." });
    }
}
