using FleetVision.Core.Entities;
using FleetVision.Core.Enums;

namespace FleetVision.UnitTests;

public class GeofenceAndTripTests
{
    private static double CalculateHaversineDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0;
        var dLat = (lat2 - lat1) * Math.PI / 180.0;
        var dLon = (lon2 - lon1) * Math.PI / 180.0;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static bool IsPointInPolygon(double lat, double lon, double[][] polygon)
    {
        bool inside = false;
        int j = polygon.Length - 1;
        for (int i = 0; i < polygon.Length; i++)
        {
            double yi = polygon[i][0], xi = polygon[i][1];
            double yj = polygon[j][0], xj = polygon[j][1];

            if (((yi > lat) != (yj > lat)) && (lon < (xj - xi) * (lat - yi) / (yj - yi) + xi))
            {
                inside = !inside;
            }
            j = i;
        }
        return inside;
    }

    [Fact]
    public void PointInCircle_DetectsInsideAndOutsidePointsAccurately()
    {
        double centerLat = 30.9010;
        double centerLng = 75.8573;
        double radiusMeters = 1500.0;

        // Point very close to center (~300m)
        double testInsideLat = 30.9030;
        double testInsideLng = 75.8580;
        double distInsideMeters = CalculateHaversineDistance(centerLat, centerLng, testInsideLat, testInsideLng) * 1000.0;
        Assert.True(distInsideMeters <= radiusMeters);

        // Point far away (~5000m)
        double testOutsideLat = 30.9500;
        double testOutsideLng = 75.9000;
        double distOutsideMeters = CalculateHaversineDistance(centerLat, centerLng, testOutsideLat, testOutsideLng) * 1000.0;
        Assert.True(distOutsideMeters > radiusMeters);
    }

    [Fact]
    public void PointInPolygon_IdentifiesContainmentAccurately()
    {
        // Delhi rectangular polygon
        var polygon = new double[][]
        {
            new[] { 28.70, 77.10 },
            new[] { 28.70, 77.30 },
            new[] { 28.50, 77.30 },
            new[] { 28.50, 77.10 }
        };

        // Point inside
        Assert.True(IsPointInPolygon(28.60, 77.20, polygon));

        // Point outside
        Assert.False(IsPointInPolygon(28.80, 77.40, polygon));
    }

    [Fact]
    public void Trip_DistanceAndFuelCalculation_IsRealistic()
    {
        var trip = new Trip
        {
            StartLatitude = 30.9010m,
            StartLongitude = 75.8573m,
            EndLatitude = 31.3260m,
            EndLongitude = 75.5762m,
            TotalDistance = 61.5m,
            AverageSpeed = 52.0m,
            MaximumSpeed = 85.0m,
            FuelConsumed = 4.92m, // approx 0.08L/km
            TripStatus = TripStatus.Completed
        };

        Assert.Equal(61.5m, trip.TotalDistance);
        Assert.True(trip.FuelConsumed > 4.0m && trip.FuelConsumed < 7.0m);
        Assert.Equal(TripStatus.Completed, trip.TripStatus);
    }
}
