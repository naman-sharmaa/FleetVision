using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using FleetVision.Application.Interfaces;

namespace FleetVision.Application.Services;

public class OsrmRoutingService : IOsrmRoutingService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OsrmRoutingService> _logger;
    private readonly string _osrmEndpoint;
    private static readonly ConcurrentDictionary<string, RouteResult> _routeCache = new();

    public OsrmRoutingService(HttpClient httpClient, IConfiguration configuration, ILogger<OsrmRoutingService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _osrmEndpoint = configuration["FleetVisionSettings:OsrmEndpoint"]
                        ?? "https://router.project-osrm.org/route/v1/driving/";
        
        _httpClient.Timeout = TimeSpan.FromSeconds(5);
    }

    public async Task<RouteResult> GetDrivingRouteAsync(double startLat, double startLng, double endLat, double endLng, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"{startLat:F4}_{startLng:F4}_{endLat:F4}_{endLng:F4}";
        if (_routeCache.TryGetValue(cacheKey, out var cachedRoute))
        {
            return cachedRoute;
        }

        try
        {
            // OSRM expects coordinates in {longitude},{latitude} format
            var sLon = startLng.ToString(CultureInfo.InvariantCulture);
            var sLat = startLat.ToString(CultureInfo.InvariantCulture);
            var eLon = endLng.ToString(CultureInfo.InvariantCulture);
            var eLat = endLat.ToString(CultureInfo.InvariantCulture);

            var url = $"{_osrmEndpoint.TrimEnd('/')}/{sLon},{sLat};{eLon},{eLat}?overview=full&geometries=geojson";
            var response = await _httpClient.GetAsync(url, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;

                if (root.TryGetProperty("code", out var code) && code.GetString() == "Ok" &&
                    root.TryGetProperty("routes", out var routes) && routes.GetArrayLength() > 0)
                {
                    var primaryRoute = routes[0];
                    var distanceMeters = primaryRoute.GetProperty("distance").GetDouble();
                    var durationSeconds = primaryRoute.GetProperty("duration").GetDouble();

                    var coordinatesArray = primaryRoute.GetProperty("geometry").GetProperty("coordinates");
                    var points = new List<RoutePoint>();

                    foreach (var coord in coordinatesArray.EnumerateArray())
                    {
                        var lon = coord[0].GetDouble();
                        var lat = coord[1].GetDouble();
                        points.Add(new RoutePoint(lat, lon));
                    }

                    var result = new RouteResult
                    {
                        Success = true,
                        TotalDistanceKm = Math.Round(distanceMeters / 1000.0, 2),
                        EstimatedDurationMinutes = Math.Round(durationSeconds / 60.0, 1),
                        Coordinates = points,
                        IsFallback = false,
                        Message = "Retrieved live OSRM driving route."
                    };

                    _routeCache[cacheKey] = result;
                    _logger.LogInformation("Fetched OSRM route: {Points} points, {Km} km", points.Count, result.TotalDistanceKm);
                    return result;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Live OSRM routing request failed. Using smooth geometric fallback.");
        }

        // Fallback: Generate interpolated route points between start and end
        var fallbackResult = GenerateFallbackRoute(startLat, startLng, endLat, endLng);
        _routeCache[cacheKey] = fallbackResult;
        return fallbackResult;
    }

    private RouteResult GenerateFallbackRoute(double startLat, double startLng, double endLat, double endLng)
    {
        var points = new List<RoutePoint>();
        int steps = 25; // 25 intermediate points for smooth road-like path
        double distKm = CalculateHaversineDistance(startLat, startLng, endLat, endLng);

        for (int i = 0; i <= steps; i++)
        {
            double factor = (double)i / steps;
            double lat = startLat + (endLat - startLat) * factor;
            double lng = startLng + (endLng - startLng) * factor;

            // Add minor realistic road curvature jitter
            if (i > 0 && i < steps)
            {
                double curve = Math.Sin(factor * Math.PI) * 0.003;
                lat += curve;
                lng -= curve * 0.5;
            }

            points.Add(new RoutePoint(lat, lng));
        }

        return new RouteResult
        {
            Success = true,
            TotalDistanceKm = Math.Round(distKm, 2),
            EstimatedDurationMinutes = Math.Round((distKm / 50.0) * 60.0, 1),
            Coordinates = points,
            IsFallback = true,
            Message = "Generated bundled fallback route."
        };
    }

    private static double CalculateHaversineDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0; // Earth radius in km
        var dLat = (lat2 - lat1) * Math.PI / 180.0;
        var dLon = (lon2 - lon1) * Math.PI / 180.0;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }
}
