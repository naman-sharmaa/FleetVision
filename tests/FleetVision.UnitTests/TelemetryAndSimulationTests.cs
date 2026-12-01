using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using FleetVision.Application.Hubs;
using FleetVision.Application.Interfaces;
using FleetVision.Application.Services;
using FleetVision.Core.DTOs;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;
using FleetVision.Infrastructure.Data;

namespace FleetVision.UnitTests;

public class TelemetryAndSimulationTests
{
    private ApplicationDbContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task OsrmService_GeneratesInterpolatedFallback_WhenOffline()
    {
        var loggerMock = new Mock<ILogger<OsrmRoutingService>>();
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c["FleetVisionSettings:OsrmEndpoint"]).Returns("http://invalid-endpoint-for-fallback-test");

        var httpClient = new HttpClient { Timeout = TimeSpan.FromMilliseconds(500) };
        var osrm = new OsrmRoutingService(httpClient, configMock.Object, loggerMock.Object);

        var result = await osrm.GetDrivingRouteAsync(30.9010, 75.8573, 31.3260, 75.5762);

        Assert.True(result.Success);
        Assert.NotEmpty(result.Coordinates);
        Assert.True(result.TotalDistanceKm > 40.0);
    }

    [Fact]
    public async Task TelemetryProcessing_UpdatesVehicleLocationAndStatus()
    {
        using var context = GetInMemoryDbContext();
        var vehicle = new Vehicle
        {
            Id = 1,
            VehicleNumber = "PB10AB1234",
            VehicleName = "Alpha Courier",
            RegistrationNumber = "PB10AB1234",
            MaximumSpeed = 90m,
            Status = VehicleStatus.Offline,
            CurrentFuelLevel = 50m,
            FuelCapacity = 75m
        };
        await context.Vehicles.AddAsync(vehicle);
        await context.SaveChangesAsync();

        var scopeMock = new Mock<IServiceScope>();
        var serviceProviderMock = new Mock<IServiceProvider>();
        serviceProviderMock.Setup(sp => sp.GetService(typeof(IFleetDataStore))).Returns(new EfFleetDataStore(context));
        scopeMock.Setup(s => s.ServiceProvider).Returns(serviceProviderMock.Object);

        var scopeFactoryMock = new Mock<IServiceScopeFactory>();
        scopeFactoryMock.Setup(s => s.CreateScope()).Returns(scopeMock.Object);

        var hubContextMock = new Mock<IHubContext<VehicleTrackingHub>>();
        var clientsMock = new Mock<IHubClients>();
        var clientProxyMock = new Mock<IClientProxy>();
        clientsMock.Setup(c => c.All).Returns(clientProxyMock.Object);
        clientsMock.Setup(c => c.Group(It.IsAny<string>())).Returns(clientProxyMock.Object);
        hubContextMock.Setup(h => h.Clients).Returns(clientsMock.Object);

        var loggerMock = new Mock<ILogger<TelemetryProcessingService>>();

        var telemetryService = new TelemetryProcessingService(scopeFactoryMock.Object, hubContextMock.Object, loggerMock.Object);

        var result = await telemetryService.ProcessTelemetryAsync(new IngestTelemetryDto
        {
            VehicleNumber = "PB10AB1234",
            Latitude = 30.9125m,
            Longitude = 75.8520m,
            Speed = 48.5m,
            Heading = 320m,
            IgnitionOn = true,
            Timestamp = DateTime.UtcNow
        });

        Assert.NotNull(result);
        Assert.Equal(VehicleStatus.Moving, result.Status);
        Assert.Equal(48.5m, result.Speed);

        var updatedVeh = await context.Vehicles.FindAsync(1);
        Assert.NotNull(updatedVeh);
        Assert.Equal(30.9125m, updatedVeh.LastLatitude);
        Assert.Equal(VehicleStatus.Moving, updatedVeh.Status);
    }

    [Fact]
    public async Task TelemetryProcessing_TriggersOverspeedingAlert()
    {
        using var context = GetInMemoryDbContext();
        var vehicle = new Vehicle
        {
            Id = 2,
            VehicleNumber = "PB08CD5678",
            VehicleName = "Heavy Truck",
            RegistrationNumber = "PB08CD5678",
            MaximumSpeed = 60m, // Low limit
            Status = VehicleStatus.Offline
        };
        await context.Vehicles.AddAsync(vehicle);
        await context.SaveChangesAsync();

        var scopeMock = new Mock<IServiceScope>();
        var serviceProviderMock = new Mock<IServiceProvider>();
        serviceProviderMock.Setup(sp => sp.GetService(typeof(IFleetDataStore))).Returns(new EfFleetDataStore(context));
        scopeMock.Setup(s => s.ServiceProvider).Returns(serviceProviderMock.Object);

        var scopeFactoryMock = new Mock<IServiceScopeFactory>();
        scopeFactoryMock.Setup(s => s.CreateScope()).Returns(scopeMock.Object);

        var hubContextMock = new Mock<IHubContext<VehicleTrackingHub>>();
        var clientsMock = new Mock<IHubClients>();
        var clientProxyMock = new Mock<IClientProxy>();
        clientsMock.Setup(c => c.All).Returns(clientProxyMock.Object);
        clientsMock.Setup(c => c.Group(It.IsAny<string>())).Returns(clientProxyMock.Object);
        hubContextMock.Setup(h => h.Clients).Returns(clientsMock.Object);

        var loggerMock = new Mock<ILogger<TelemetryProcessingService>>();
        var telemetryService = new TelemetryProcessingService(scopeFactoryMock.Object, hubContextMock.Object, loggerMock.Object);

        // Speed 85 exceeds 60
        await telemetryService.ProcessTelemetryAsync(new IngestTelemetryDto
        {
            VehicleNumber = "PB08CD5678",
            Latitude = 30.9125m,
            Longitude = 75.8520m,
            Speed = 85.0m,
            Heading = 320m,
            IgnitionOn = true,
            Timestamp = DateTime.UtcNow
        });

        var alert = await context.Alerts.FirstOrDefaultAsync(a => a.VehicleId == 2 && a.AlertType == AlertType.Overspeeding);
        Assert.NotNull(alert);
        Assert.Equal(AlertSeverity.High, alert.Severity);
    }

    [Fact]
    public async Task GpsSimulationManager_StartAndStop_ChangesVehicleState()
    {
        using var context = GetInMemoryDbContext();
        var vehicle = new Vehicle
        {
            Id = 3,
            VehicleNumber = "HR26EF9012",
            VehicleName = "Corporate Sedan",
            RegistrationNumber = "HR26EF9012",
            MaximumSpeed = 100m
        };
        var route = new SavedRoute
        {
            Id = 1,
            Name = "City Route",
            RouteCoordinates = JsonSerializer.Serialize(new double[][] { new[] { 30.7, 76.7 }, new[] { 30.8, 76.8 } })
        };
        var config = new SimulatorConfiguration
        {
            VehicleId = 3,
            Vehicle = vehicle,
            RouteId = 1,
            Route = route,
            IsEnabled = true,
            IsRunning = false
        };

        await context.Vehicles.AddAsync(vehicle);
        await context.SavedRoutes.AddAsync(route);
        await context.SimulatorConfigurations.AddAsync(config);
        await context.SaveChangesAsync();

        var scopeMock = new Mock<IServiceScope>();
        var serviceProviderMock = new Mock<IServiceProvider>();
        serviceProviderMock.Setup(sp => sp.GetService(typeof(IFleetDataStore))).Returns(new EfFleetDataStore(context));
        scopeMock.Setup(s => s.ServiceProvider).Returns(serviceProviderMock.Object);

        var scopeFactoryMock = new Mock<IServiceScopeFactory>();
        scopeFactoryMock.Setup(s => s.CreateScope()).Returns(scopeMock.Object);

        var osrmMock = new Mock<IOsrmRoutingService>();
        var loggerMock = new Mock<ILogger<GpsSimulationManager>>();

        var manager = new GpsSimulationManager(scopeFactoryMock.Object, osrmMock.Object, loggerMock.Object);

        await manager.InitializeFromDatabaseAsync();
        var statusBefore = await manager.GetStatusAsync();
        Assert.False(statusBefore.AnyRunning);

        // Start
        await manager.StartVehicleSimulationAsync(3);
        var statusAfterStart = await manager.GetStatusAsync();
        Assert.True(statusAfterStart.AnyRunning);
        Assert.Equal(1, statusAfterStart.ActiveCount);

        // Stop
        await manager.StopVehicleSimulationAsync(3);
        var statusAfterStop = await manager.GetStatusAsync();
        Assert.False(statusAfterStop.AnyRunning);
    }
}
