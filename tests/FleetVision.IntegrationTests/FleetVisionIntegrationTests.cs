using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using FleetVision.Core.DTOs;

namespace FleetVision.IntegrationTests;

public class FleetVisionIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public FleetVisionIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [Fact]
    public async Task RootEndpoint_RedirectsOrLoadsDashboard()
    {
        var response = await _client.GetAsync("/");
        Assert.True(response.StatusCode == HttpStatusCode.OK ||
                    response.StatusCode == HttpStatusCode.Redirect ||
                    response.StatusCode == HttpStatusCode.MovedPermanently);
    }

    [Fact]
    public async Task AccountLogin_ReturnsSuccessStatusCode()
    {
        var response = await _client.GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ApiVehicles_ReturnsSuccessStatusCodeAndData()
    {
        var response = await _client.GetAsync("/api/vehicles");
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Status: {response.StatusCode}, Content: {content}");

        var vehicles = await response.Content.ReadFromJsonAsync<List<VehicleDto>>();
        Assert.NotNull(vehicles);
        Assert.NotEmpty(vehicles);
    }

    [Fact]
    public async Task ApiSimulatorStatus_ReturnsSuccessStatusCode()
    {
        var response = await _client.GetAsync("/api/simulator/status");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var status = await response.Content.ReadFromJsonAsync<SimulatorStatusDto>();
        Assert.NotNull(status);
        Assert.True(status.TotalSimulatedVehicles > 0);
    }

    [Fact]
    public async Task ApiTelemetryIngest_ValidKey_ReturnsSuccess()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/telemetry/ingest")
        {
            Content = JsonContent.Create(new IngestTelemetryDto
            {
                VehicleNumber = "PB10AB1234",
                Latitude = 30.9010m,
                Longitude = 75.8573m,
                Speed = 45m,
                Heading = 180m,
                IgnitionOn = true
            })
        };
        request.Headers.Add("X-API-KEY", "FV-DEVICE-KEY-DEMO-2026");

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ApiTrackingLive_ReturnsSuccessStatusCode()
    {
        var response = await _client.GetAsync("/api/tracking/live");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var list = await response.Content.ReadFromJsonAsync<List<VehicleTelemetryDto>>();
        Assert.NotNull(list);
    }

    [Fact]
    public async Task ApiGeofences_ReturnsSuccessStatusCode()
    {
        var response = await _client.GetAsync("/api/geofences");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var list = await response.Content.ReadFromJsonAsync<List<GeofenceDto>>();
        Assert.NotNull(list);
        Assert.NotEmpty(list);
    }

    [Fact]
    public async Task ApiAlerts_ReturnsSuccessStatusCode()
    {
        var response = await _client.GetAsync("/api/alerts");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ApiTrips_ReturnsSuccessStatusCode()
    {
        var response = await _client.GetAsync("/api/trips");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ApiTelemetryIngest_WithoutApiKey_ReturnsUnauthorized()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/telemetry/ingest")
        {
            Content = JsonContent.Create(new IngestTelemetryDto
            {
                VehicleNumber = "PB10AB1234",
                Latitude = 30.9010m,
                Longitude = 75.8573m,
                Speed = 45m,
                Heading = 180m,
                IgnitionOn = true
            })
        };

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
