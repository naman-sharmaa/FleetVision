using FleetVision.Core.DTOs;

namespace FleetVision.Application.Interfaces;

public interface ITelemetryProcessingService
{
    Task<VehicleTelemetryDto?> ProcessTelemetryAsync(IngestTelemetryDto telemetry, CancellationToken cancellationToken = default);
    Task<FleetStatsDto> GetFleetStatsAsync(CancellationToken cancellationToken = default);
}
