using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using FleetVision.Core.DTOs;

namespace FleetVision.IntegrationTests;

public class FleetVisionIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public FleetVisionIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private HttpClient CreateUnauthenticatedClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

    private async Task<HttpClient> CreateAuthenticatedAdminClientAsync()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var loginGet = await client.GetAsync("/Account/Login");
        var loginHtml = await loginGet.Content.ReadAsStringAsync();
        var match = Regex.Match(loginHtml, @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""");
        var token = match.Success ? match.Groups[1].Value : "";

        var form = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Email", "admin@fleetvision.com"),
            new KeyValuePair<string, string>("Password", "Admin@123456"),
            new KeyValuePair<string, string>("RememberMe", "false")
        });

        var loginPost = await client.PostAsync("/Account/Login", form);
        Assert.Equal(HttpStatusCode.Redirect, loginPost.StatusCode);
        return client;
    }

    [Fact]
    public async Task RootEndpoint_RedirectsToLogin_WhenUnauthenticated()
    {
        var client = CreateUnauthenticatedClient();
        var response = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.ToString() ?? "");
    }

    [Fact]
    public async Task ProtectedPagesAndApis_RedirectToLogin_WhenUnauthenticated()
    {
        var client = CreateUnauthenticatedClient();
        var dashRes = await client.GetAsync("/Dashboard");
        var vehiclesRes = await client.GetAsync("/Vehicles");
        var apiRes = await client.GetAsync("/api/vehicles");

        Assert.Equal(HttpStatusCode.Redirect, dashRes.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, vehiclesRes.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, apiRes.StatusCode);
    }

    [Fact]
    public async Task AccountLogin_AndRegister_ReturnSuccessStatusCode()
    {
        var client = CreateUnauthenticatedClient();
        var loginRes = await client.GetAsync("/Account/Login");
        var registerRes = await client.GetAsync("/Account/Register");
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        Assert.Equal(HttpStatusCode.OK, registerRes.StatusCode);
    }

    [Fact]
    public async Task ApiVehicles_ReturnsSuccessStatusCodeAndData_WhenAuthenticated()
    {
        var client = await CreateAuthenticatedAdminClientAsync();
        var response = await client.GetAsync("/api/vehicles");
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Status: {response.StatusCode}, Content: {content}");

        var vehicles = await response.Content.ReadFromJsonAsync<List<VehicleDto>>();
        Assert.NotNull(vehicles);
        Assert.NotEmpty(vehicles);
    }

    [Fact]
    public async Task ApiSimulatorStatus_ReturnsSuccessStatusCode_WhenAuthenticated()
    {
        var client = await CreateAuthenticatedAdminClientAsync();
        var response = await client.GetAsync("/api/simulator/status");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var status = await response.Content.ReadFromJsonAsync<SimulatorStatusDto>();
        Assert.NotNull(status);
        Assert.True(status.TotalSimulatedVehicles > 0);
    }

    [Fact]
    public async Task ApiTelemetryIngest_ValidKey_ReturnsSuccess()
    {
        var client = CreateUnauthenticatedClient();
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

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ApiTrackingLive_ReturnsSuccessStatusCode_WhenAuthenticated()
    {
        var client = await CreateAuthenticatedAdminClientAsync();
        var response = await client.GetAsync("/api/tracking/live");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var list = await response.Content.ReadFromJsonAsync<List<VehicleTelemetryDto>>();
        Assert.NotNull(list);
    }

    [Fact]
    public async Task ApiGeofences_ReturnsSuccessStatusCode_WhenAuthenticated()
    {
        var client = await CreateAuthenticatedAdminClientAsync();
        var response = await client.GetAsync("/api/geofences");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var list = await response.Content.ReadFromJsonAsync<List<GeofenceDto>>();
        Assert.NotNull(list);
        Assert.NotEmpty(list);
    }

    [Fact]
    public async Task ApiAlerts_ReturnsSuccessStatusCode_WhenAuthenticated()
    {
        var client = await CreateAuthenticatedAdminClientAsync();
        var response = await client.GetAsync("/api/alerts");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ApiTrips_ReturnsSuccessStatusCode_WhenAuthenticated()
    {
        var client = await CreateAuthenticatedAdminClientAsync();
        var response = await client.GetAsync("/api/trips");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ApiTelemetryIngest_WithoutApiKey_ReturnsUnauthorized()
    {
        var client = CreateUnauthenticatedClient();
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

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
