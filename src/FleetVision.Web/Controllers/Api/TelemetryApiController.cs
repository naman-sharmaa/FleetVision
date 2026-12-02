using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using FleetVision.Application.Interfaces;
using FleetVision.Core.DTOs;

namespace FleetVision.Web.Controllers.Api;

[ApiController]
[Route("api/telemetry")]
public class TelemetryApiController : ControllerBase
{
    private readonly ITelemetryProcessingService _telemetryService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TelemetryApiController> _logger;

    public TelemetryApiController(
        ITelemetryProcessingService telemetryService,
        IConfiguration configuration,
        ILogger<TelemetryApiController> logger)
    {
        _telemetryService = telemetryService;
        _configuration = configuration;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpPost("ingest")]
    public async Task<IActionResult> IngestTelemetry([FromBody] IngestTelemetryDto dto)
    {
        // Check API key for physical GPS hardware security
        var configuredKey = _configuration.GetValue<string>("FleetVisionSettings:DeviceApiKey") ?? "FV-DEVICE-KEY-DEMO-2026";
        if (!Request.Headers.TryGetValue("X-API-KEY", out var providedKey) || providedKey != configuredKey)
        {
            return Unauthorized(new { message = "Missing or invalid device API key (X-API-KEY header required)." });
        }

        if (string.IsNullOrWhiteSpace(dto.VehicleNumber))
        {
            return BadRequest(new { message = "VehicleNumber is required." });
        }

        var result = await _telemetryService.ProcessTelemetryAsync(dto);
        if (result == null)
        {
            return BadRequest(new { message = "Telemetry could not be processed. Verify coordinates and vehicle number." });
        }

        return Ok(new { success = true, telemetry = result });
    }

    [HttpGet("stats")]
    public async Task<ActionResult<FleetStatsDto>> GetFleetStats()
    {
        var stats = await _telemetryService.GetFleetStatsAsync();
        return Ok(stats);
    }
}
