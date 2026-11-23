using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;
using FleetVision.Infrastructure.Data;

namespace FleetVision.UnitTests;

public class AuthenticationAndEntityTests
{
    private ApplicationDbContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public void Vehicle_DefaultProperties_AreInitializedCorrectly()
    {
        var vehicle = new Vehicle
        {
            VehicleNumber = "PB10AB1234",
            VehicleName = "Alpha Courier",
            RegistrationNumber = "PB10AB1234",
            VehicleType = VehicleType.DeliveryVan,
            FuelCapacity = 75m,
            CurrentFuelLevel = 60m
        };

        Assert.Equal("PB10AB1234", vehicle.VehicleNumber);
        Assert.Equal(VehicleType.DeliveryVan, vehicle.VehicleType);
        Assert.Equal(VehicleStatus.Offline, vehicle.Status);
        Assert.False(vehicle.IsDeleted);
        Assert.Equal("Good", vehicle.HealthStatus);
    }

    [Fact]
    public async Task CanAddAndRetrieveVehicle_WithDbContext()
    {
        using var context = GetInMemoryDbContext();
        var vehicle = new Vehicle
        {
            VehicleNumber = "HR26EF9012",
            VehicleName = "Test Sedan",
            RegistrationNumber = "HR26EF9012",
            VehicleType = VehicleType.Sedan,
            Status = VehicleStatus.Moving,
            LastLatitude = 30.7333m,
            LastLongitude = 76.7794m,
            LastKnownSpeed = 45m
        };

        await context.Vehicles.AddAsync(vehicle);
        await context.SaveChangesAsync();

        var retrieved = await context.Vehicles.FirstOrDefaultAsync(v => v.VehicleNumber == "HR26EF9012");
        Assert.NotNull(retrieved);
        Assert.Equal(VehicleStatus.Moving, retrieved.Status);
        Assert.Equal(30.7333m, retrieved.LastLatitude);
    }

    [Fact]
    public async Task Driver_CanBeAssignedToVehicle()
    {
        using var context = GetInMemoryDbContext();
        var vehicle = new Vehicle
        {
            VehicleNumber = "PB08CD5678",
            VehicleName = "Heavy Truck",
            RegistrationNumber = "PB08CD5678"
        };
        await context.Vehicles.AddAsync(vehicle);
        await context.SaveChangesAsync();

        var driver = new Driver
        {
            UserId = "user-123",
            LicenseNumber = "PB0820200005678",
            AssignedVehicleId = vehicle.Id,
            EmploymentStatus = EmploymentStatus.Active
        };
        await context.Drivers.AddAsync(driver);
        await context.SaveChangesAsync();

        var retrievedDriver = await context.Drivers.Include(d => d.AssignedVehicle).FirstOrDefaultAsync(d => d.UserId == "user-123");
        Assert.NotNull(retrievedDriver);
        Assert.NotNull(retrievedDriver.AssignedVehicle);
        Assert.Equal("PB08CD5678", retrievedDriver.AssignedVehicle.VehicleNumber);
    }

    [Fact]
    public async Task Telemetry_CanBeLoggedForVehicle()
    {
        using var context = GetInMemoryDbContext();
        var location = new VehicleLocation
        {
            VehicleId = 1,
            Latitude = 30.9010m,
            Longitude = 75.8573m,
            Speed = 55.4m,
            Heading = 120m,
            Altitude = 230m,
            Accuracy = 4.5m,
            Source = "Simulator",
            IgnitionOn = true,
            RecordedAt = DateTime.UtcNow
        };

        await context.VehicleLocations.AddAsync(location);
        await context.SaveChangesAsync();

        var retrieved = await context.VehicleLocations.FirstOrDefaultAsync(l => l.VehicleId == 1);
        Assert.NotNull(retrieved);
        Assert.Equal(30.9010m, retrieved.Latitude);
        Assert.True(retrieved.IgnitionOn);
    }

    [Fact]
    public async Task Alert_CanBeCreatedAndAcknowledged()
    {
        using var context = GetInMemoryDbContext();
        var alert = new Alert
        {
            VehicleId = 1,
            AlertType = AlertType.Overspeeding,
            Severity = AlertSeverity.High,
            Title = "Overspeeding Alert",
            Description = "Vehicle exceeded limit",
            Latitude = 30.9125m,
            Longitude = 75.8520m,
            IsAcknowledged = false
        };

        await context.Alerts.AddAsync(alert);
        await context.SaveChangesAsync();

        alert.IsAcknowledged = true;
        alert.AcknowledgedBy = "admin@fleetvision.com";
        alert.AcknowledgedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();

        var retrieved = await context.Alerts.FirstOrDefaultAsync(a => a.VehicleId == 1);
        Assert.NotNull(retrieved);
        Assert.True(retrieved.IsAcknowledged);
        Assert.Equal("admin@fleetvision.com", retrieved.AcknowledgedBy);
    }
}
