namespace FleetVision.Application.Interfaces;

public class RoutePoint
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public RoutePoint(double lat, double lng)
    {
        Latitude = lat;
        Longitude = lng;
    }
}

public class RouteResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public double TotalDistanceKm { get; set; }
    public double EstimatedDurationMinutes { get; set; }
    public List<RoutePoint> Coordinates { get; set; } = new();
    public bool IsFallback { get; set; } = false;
}

public interface IOsrmRoutingService
{
    Task<RouteResult> GetDrivingRouteAsync(double startLat, double startLng, double endLat, double endLng, CancellationToken cancellationToken = default);
}
