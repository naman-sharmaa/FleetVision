using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using FleetVision.Application.Interfaces;
using FleetVision.Core.Entities;
using FleetVision.Core.Enums;
using System.Text.Json;

namespace FleetVision.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IFleetDataStore>();
        var efContext = scope.ServiceProvider.GetService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        try
        {
            if (efContext != null)
            {
                await efContext.Database.EnsureCreatedAsync();
            }

            // 1. Seed Roles
            string[] roles = { "Admin", "Driver" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                    logger.LogInformation("Role created: {Role}", role);
                }
            }

            // 2. Seed Admin User
            const string adminEmail = "admin@fleetvision.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "Fleet Administrator",
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(adminUser, "Admin@123456");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                    logger.LogInformation("Admin user created: {Email}", adminEmail);
                }
            }

            // 3. Seed Saved Routes (Real Indian Highway & City Routes)
            if (!await store.AnySavedRoutesAsync())
            {
                var routes = new List<SavedRoute>
                {
                    new SavedRoute
                    {
                        Name = "NH44 Ludhiana to Jalandhar Express Corridor",
                        Description = "Major Punjab logistics corridor along NH44 passing through Phagwara",
                        TotalDistance = 61.5m,
                        EstimatedDuration = 72m,
                        RouteCoordinates = JsonSerializer.Serialize(new double[][]
                        {
                            new[] { 30.9010, 75.8573 },
                            new[] { 30.9125, 75.8520 },
                            new[] { 30.9250, 75.8450 },
                            new[] { 30.9400, 75.8380 },
                            new[] { 30.9650, 75.8250 },
                            new[] { 31.0000, 75.8050 },
                            new[] { 31.0450, 75.7850 },
                            new[] { 31.1000, 75.7600 },
                            new[] { 31.1400, 75.7450 },
                            new[] { 31.1800, 75.7300 },
                            new[] { 31.2230, 75.7710 }, // Phagwara
                            new[] { 31.2500, 75.7400 },
                            new[] { 31.2800, 75.6900 },
                            new[] { 31.3000, 75.6300 },
                            new[] { 31.3260, 75.5762 }  // Jalandhar City Center
                        }),
                        CreatedAt = DateTime.UtcNow
                    },
                    new SavedRoute
                    {
                        Name = "Chandigarh to Mohali IT City Circuit",
                        Description = "Urban tech route connecting Sector 17 Plaza, Tribune Chowk, and Aerocity",
                        TotalDistance = 24.8m,
                        EstimatedDuration = 38m,
                        RouteCoordinates = JsonSerializer.Serialize(new double[][]
                        {
                            new[] { 30.7333, 76.7794 }, // Sector 17
                            new[] { 30.7250, 76.7850 },
                            new[] { 30.7100, 76.7950 }, // Tribune Chowk
                            new[] { 30.6950, 76.7800 },
                            new[] { 30.6800, 76.7650 },
                            new[] { 30.6650, 76.7450 }, // Phase 8 Mohali
                            new[] { 30.6500, 76.7300 },
                            new[] { 30.6350, 76.7150 }  // Mohali Aerocity
                        }),
                        CreatedAt = DateTime.UtcNow
                    },
                    new SavedRoute
                    {
                        Name = "Amritsar Golden Gate to Wagah Border",
                        Description = "Heritage and border transit link along Grand Trunk Road",
                        TotalDistance = 32.0m,
                        EstimatedDuration = 45m,
                        RouteCoordinates = JsonSerializer.Serialize(new double[][]
                        {
                            new[] { 31.6200, 74.9200 }, // Golden Gate
                            new[] { 31.6340, 74.8723 }, // Amritsar City
                            new[] { 31.6450, 74.8300 },
                            new[] { 31.6600, 74.7700 },
                            new[] { 31.6900, 74.6800 },
                            new[] { 31.7450, 74.5750 }  // Attari/Wagah
                        }),
                        CreatedAt = DateTime.UtcNow
                    },
                    new SavedRoute
                    {
                        Name = "Delhi Outer Ring Logistics Loop",
                        Description = "Heavy transit corridor connecting Rohini, Azadpur, Kashmere Gate and Okhla",
                        TotalDistance = 48.0m,
                        EstimatedDuration = 85m,
                        RouteCoordinates = JsonSerializer.Serialize(new double[][]
                        {
                            new[] { 28.7150, 77.1200 }, // Rohini
                            new[] { 28.7050, 77.1700 }, // Azadpur
                            new[] { 28.6700, 77.2300 }, // Kashmere Gate
                            new[] { 28.6300, 77.2500 }, // ITO
                            new[] { 28.5800, 77.2500 }, // Ashram
                            new[] { 28.5355, 77.2710 }  // Okhla Phase 3
                        }),
                        CreatedAt = DateTime.UtcNow
                    },
                    new SavedRoute
                    {
                        Name = "Bengaluru Electronic City - Whitefield Tech Flyover",
                        Description = "High-tech corridor via Outer Ring Road and Hosur Road",
                        TotalDistance = 35.5m,
                        EstimatedDuration = 65m,
                        RouteCoordinates = JsonSerializer.Serialize(new double[][]
                        {
                            new[] { 12.8452, 77.6602 }, // Electronic City
                            new[] { 12.8900, 77.6500 }, // Silk Board
                            new[] { 12.9250, 77.6850 }, // Bellandur
                            new[] { 12.9550, 77.7000 }, // Marathahalli
                            new[] { 12.9716, 77.7500 }  // Whitefield ITPL
                        }),
                        CreatedAt = DateTime.UtcNow
                    }
                };

                await store.SeedSavedRoutesAsync(routes);
                logger.LogInformation("Seeded {Count} saved routes", routes.Count);
            }

            var savedRoutes = await store.GetSavedRoutesAsync();

            // 4. Seed Vehicles (10 Realistic Vehicles)
            if (!await store.AnyVehiclesAsync())
            {
                var vehicles = new List<Vehicle>
                {
                    new Vehicle
                    {
                        VehicleNumber = "PB10AB1234",
                        VehicleName = "Alpha Express Courier Van",
                        VehicleType = VehicleType.DeliveryVan,
                        Model = "Sprinter 316 CDI",
                        Manufacturer = "Mercedes-Benz",
                        RegistrationNumber = "PB10AB1234",
                        FuelType = FuelType.Diesel,
                        FuelCapacity = 75m,
                        CurrentFuelLevel = 62m,
                        MaximumSpeed = 95m,
                        Status = VehicleStatus.Moving,
                        LastLatitude = 30.9250m,
                        LastLongitude = 75.8450m,
                        LastKnownSpeed = 58.4m,
                        LastHeading = 320m,
                        LastTelemetryAt = DateTime.UtcNow.AddSeconds(-15),
                        HealthStatus = "Good",
                        MaintenanceDueDate = DateTime.UtcNow.AddMonths(3),
                        CreatedAt = DateTime.UtcNow.AddDays(-60)
                    },
                    new Vehicle
                    {
                        VehicleNumber = "PB08CD5678",
                        VehicleName = "Northern Freight Hauler",
                        VehicleType = VehicleType.HeavyTruck,
                        Model = "Prima 4028.S",
                        Manufacturer = "Tata Motors",
                        RegistrationNumber = "PB08CD5678",
                        FuelType = FuelType.Diesel,
                        FuelCapacity = 300m,
                        CurrentFuelLevel = 210m,
                        MaximumSpeed = 80m,
                        Status = VehicleStatus.Moving,
                        LastLatitude = 31.1400m,
                        LastLongitude = 75.7450m,
                        LastKnownSpeed = 64.0m,
                        LastHeading = 330m,
                        LastTelemetryAt = DateTime.UtcNow.AddSeconds(-10),
                        HealthStatus = "Good",
                        MaintenanceDueDate = DateTime.UtcNow.AddMonths(2),
                        CreatedAt = DateTime.UtcNow.AddDays(-90)
                    },
                    new Vehicle
                    {
                        VehicleNumber = "HR26EF9012",
                        VehicleName = "Executive Corporate Sedan",
                        VehicleType = VehicleType.Sedan,
                        Model = "City ZX i-VTEC",
                        Manufacturer = "Honda",
                        RegistrationNumber = "HR26EF9012",
                        FuelType = FuelType.Petrol,
                        FuelCapacity = 40m,
                        CurrentFuelLevel = 32m,
                        MaximumSpeed = 110m,
                        Status = VehicleStatus.Idle,
                        LastLatitude = 30.7333m,
                        LastLongitude = 76.7794m,
                        LastKnownSpeed = 0m,
                        LastHeading = 90m,
                        LastTelemetryAt = DateTime.UtcNow.AddMinutes(-3),
                        HealthStatus = "Warning",
                        MaintenanceDueDate = DateTime.UtcNow.AddDays(5),
                        CreatedAt = DateTime.UtcNow.AddDays(-45)
                    },
                    new Vehicle
                    {
                        VehicleNumber = "DL01GH3456",
                        VehicleName = "Rapid Response Patrol SUV",
                        VehicleType = VehicleType.SUV,
                        Model = "XUV700 AX7L",
                        Manufacturer = "Mahindra",
                        RegistrationNumber = "DL01GH3456",
                        FuelType = FuelType.Diesel,
                        FuelCapacity = 60m,
                        CurrentFuelLevel = 48m,
                        MaximumSpeed = 105m,
                        Status = VehicleStatus.Moving,
                        LastLatitude = 28.6700m,
                        LastLongitude = 77.2300m,
                        LastKnownSpeed = 46.5m,
                        LastHeading = 180m,
                        LastTelemetryAt = DateTime.UtcNow.AddSeconds(-20),
                        HealthStatus = "Good",
                        MaintenanceDueDate = DateTime.UtcNow.AddMonths(4),
                        CreatedAt = DateTime.UtcNow.AddDays(-120)
                    },
                    new Vehicle
                    {
                        VehicleNumber = "CH01IJ7890",
                        VehicleName = "Intercity Luxury Sleeper",
                        VehicleType = VehicleType.Bus,
                        Model = "9600 Luxury Coach",
                        Manufacturer = "Volvo",
                        RegistrationNumber = "CH01IJ7890",
                        FuelType = FuelType.Diesel,
                        FuelCapacity = 400m,
                        CurrentFuelLevel = 330m,
                        MaximumSpeed = 90m,
                        Status = VehicleStatus.Moving,
                        LastLatitude = 30.6800m,
                        LastLongitude = 76.7650m,
                        LastKnownSpeed = 52.0m,
                        LastHeading = 210m,
                        LastTelemetryAt = DateTime.UtcNow.AddSeconds(-8),
                        HealthStatus = "Good",
                        MaintenanceDueDate = DateTime.UtcNow.AddMonths(1),
                        CreatedAt = DateTime.UtcNow.AddDays(-150)
                    },
                    new Vehicle
                    {
                        VehicleNumber = "KA05KL1234",
                        VehicleName = "Tech Corridor Pickup",
                        VehicleType = VehicleType.PickupTruck,
                        Model = "D-Max V-Cross 4x4",
                        Manufacturer = "Isuzu",
                        RegistrationNumber = "KA05KL1234",
                        FuelType = FuelType.Diesel,
                        FuelCapacity = 55m,
                        CurrentFuelLevel = 40m,
                        MaximumSpeed = 95m,
                        Status = VehicleStatus.Moving,
                        LastLatitude = 12.9250m,
                        LastLongitude = 77.6850m,
                        LastKnownSpeed = 38.0m,
                        LastHeading = 45m,
                        LastTelemetryAt = DateTime.UtcNow.AddSeconds(-12),
                        HealthStatus = "Good",
                        MaintenanceDueDate = DateTime.UtcNow.AddMonths(5),
                        CreatedAt = DateTime.UtcNow.AddDays(-30)
                    },
                    new Vehicle
                    {
                        VehicleNumber = "MH12MN5678",
                        VehicleName = "Suburban Cargo Carrier",
                        VehicleType = VehicleType.DeliveryVan,
                        Model = "Traveller Delivery 3350",
                        Manufacturer = "Force Motors",
                        RegistrationNumber = "MH12MN5678",
                        FuelType = FuelType.Diesel,
                        FuelCapacity = 70m,
                        CurrentFuelLevel = 28m,
                        MaximumSpeed = 85m,
                        Status = VehicleStatus.Idle,
                        LastLatitude = 31.6450m,
                        LastLongitude = 74.8300m,
                        LastKnownSpeed = 0m,
                        LastHeading = 270m,
                        LastTelemetryAt = DateTime.UtcNow.AddMinutes(-5),
                        HealthStatus = "Good",
                        MaintenanceDueDate = DateTime.UtcNow.AddMonths(2),
                        CreatedAt = DateTime.UtcNow.AddDays(-75)
                    },
                    new Vehicle
                    {
                        VehicleNumber = "RJ14OP9012",
                        VehicleName = "Desert Logistics Multi-Axle",
                        VehicleType = VehicleType.HeavyTruck,
                        Model = "2820 Heavy Duty",
                        Manufacturer = "Ashok Leyland",
                        RegistrationNumber = "RJ14OP9012",
                        FuelType = FuelType.Diesel,
                        FuelCapacity = 350m,
                        CurrentFuelLevel = 290m,
                        MaximumSpeed = 80m,
                        Status = VehicleStatus.Moving,
                        LastLatitude = 28.5800m,
                        LastLongitude = 77.2500m,
                        LastKnownSpeed = 55.0m,
                        LastHeading = 175m,
                        LastTelemetryAt = DateTime.UtcNow.AddSeconds(-5),
                        HealthStatus = "Good",
                        MaintenanceDueDate = DateTime.UtcNow.AddMonths(3),
                        CreatedAt = DateTime.UtcNow.AddDays(-110)
                    },
                    new Vehicle
                    {
                        VehicleNumber = "TS09QR3456",
                        VehicleName = "Highway Escort SUV",
                        VehicleType = VehicleType.SUV,
                        Model = "Fortuner Legender 4x4",
                        Manufacturer = "Toyota",
                        RegistrationNumber = "TS09QR3456",
                        FuelType = FuelType.Diesel,
                        FuelCapacity = 80m,
                        CurrentFuelLevel = 70m,
                        MaximumSpeed = 115m,
                        Status = VehicleStatus.Idle,
                        LastLatitude = 12.8452m,
                        LastLongitude = 77.6602m,
                        LastKnownSpeed = 0m,
                        LastHeading = 0m,
                        LastTelemetryAt = DateTime.UtcNow.AddMinutes(-8),
                        HealthStatus = "Good",
                        MaintenanceDueDate = DateTime.UtcNow.AddMonths(6),
                        CreatedAt = DateTime.UtcNow.AddDays(-40)
                    },
                    new Vehicle
                    {
                        VehicleNumber = "GJ01ST7890",
                        VehicleName = "Staff Transit Sedan",
                        VehicleType = VehicleType.Sedan,
                        Model = "Verna SX Turbo",
                        Manufacturer = "Hyundai",
                        RegistrationNumber = "GJ01ST7890",
                        FuelType = FuelType.Petrol,
                        FuelCapacity = 45m,
                        CurrentFuelLevel = 38m,
                        MaximumSpeed = 105m,
                        Status = VehicleStatus.Offline,
                        LastLatitude = 30.6350m,
                        LastLongitude = 76.7150m,
                        LastKnownSpeed = 0m,
                        LastHeading = 180m,
                        LastTelemetryAt = DateTime.UtcNow.AddHours(-2),
                        HealthStatus = "Needs Service",
                        MaintenanceDueDate = DateTime.UtcNow.AddDays(-2),
                        CreatedAt = DateTime.UtcNow.AddDays(-180)
                    }
                };

                await store.SeedVehiclesAsync(vehicles);
                logger.LogInformation("Seeded 10 vehicles");
            }

            var vehiclesList = await store.GetVehiclesAsync();

            // 5. Seed Drivers and Accounts (5 Drivers)
            if (!await store.AnyDriversAsync())
            {
                var driverDefs = new[]
                {
                    (Email: "driver1@fleetvision.com", Name: "Harpreet Singh", License: "PB1020210001234", Phone: "+91 98765 43210", VehicleIdx: 0),
                    (Email: "driver2@fleetvision.com", Name: "Rajesh Kumar", License: "PB0820200005678", Phone: "+91 98123 45678", VehicleIdx: 1),
                    (Email: "driver3@fleetvision.com", Name: "Gurpreet Kaur", License: "HR2620220009012", Phone: "+91 98888 12345", VehicleIdx: 2),
                    (Email: "driver4@fleetvision.com", Name: "Amit Sharma", License: "DL0120190003456", Phone: "+91 99999 88888", VehicleIdx: 3),
                    (Email: "driver5@fleetvision.com", Name: "Vikramjit Singh", License: "CH0120230007890", Phone: "+91 97777 66666", VehicleIdx: 4)
                };

                var seededDrivers = new List<Driver>();
                foreach (var d in driverDefs)
                {
                    var user = await userManager.FindByEmailAsync(d.Email);
                    if (user == null)
                    {
                        user = new ApplicationUser
                        {
                            UserName = d.Email,
                            Email = d.Email,
                            FullName = d.Name,
                            EmailConfirmed = true,
                            IsActive = true,
                            CreatedAt = DateTime.UtcNow
                        };

                        var result = await userManager.CreateAsync(user, "Driver@123456");
                        if (result.Succeeded)
                        {
                            await userManager.AddToRoleAsync(user, "Driver");

                            seededDrivers.Add(new Driver
                            {
                                UserId = user.Id,
                                LicenseNumber = d.License,
                                LicenseExpiry = DateTime.UtcNow.AddYears(3),
                                PhoneNumber = d.Phone,
                                EmploymentStatus = EmploymentStatus.Active,
                                AssignedVehicleId = vehiclesList.Count > d.VehicleIdx ? vehiclesList[d.VehicleIdx].Id : null,
                                CreatedAt = DateTime.UtcNow
                            });
                        }
                    }
                }
                await store.SeedDriversAsync(seededDrivers);
                logger.LogInformation("Seeded 5 driver accounts and profiles");
            }

            var driversList = await store.GetDriversAsync();

            // 6. Seed Simulator Configurations (1 per vehicle; only 3 active by default for realistic traffic)
            if (!await store.AnySimulatorConfigsAsync() && savedRoutes.Any())
            {
                var activeByDefault = new HashSet<string> { "PB10AB1234", "DL01GH3456", "KA05KL1234" };
                var configs = new List<SimulatorConfiguration>();
                for (int i = 0; i < vehiclesList.Count; i++)
                {
                    var vehicle = vehiclesList[i];
                    // Match vehicles to distinct regional routes
                    int routeIdx = vehicle.VehicleNumber switch
                    {
                        "PB10AB1234" or "PB08CD5678" => 0,
                        "HR26EF9012" or "CH01IJ7890" or "GJ01ST7890" => 1,
                        "MH12MN5678" => 2,
                        "DL01GH3456" or "RJ14OP9012" => 3,
                        _ => 4
                    };
                    var route = savedRoutes[routeIdx % savedRoutes.Count];

                    configs.Add(new SimulatorConfiguration
                    {
                        VehicleId = vehicle.Id,
                        IsEnabled = true,
                        IsRunning = activeByDefault.Contains(vehicle.VehicleNumber),
                        RouteId = route.Id,
                        SimulationSpeedMultiplier = 1.0m,
                        UpdateIntervalSeconds = 2.0m,
                        LoopRoute = true,
                        CurrentCoordinateIndex = (i * 2) % 5,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                await store.SeedSimulatorConfigsAsync(configs);
                logger.LogInformation("Seeded 10 simulator configurations");
            }

            // 7. Seed Geofences
            if (!await store.AnyGeofencesAsync())
            {
                var geofences = new List<Geofence>
                {
                    new Geofence
                    {
                        Name = "Ludhiana Logistics Hub",
                        Description = "Main cargo distribution center and warehouse depot",
                        ShapeType = GeofenceShapeType.Circle,
                        GeofenceType = GeofenceType.PermittedZone,
                        CenterLatitude = 30.9010m,
                        CenterLongitude = 75.8573m,
                        Radius = 1500m,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Geofence
                    {
                        Name = "Phagwara NH44 Transit Zone",
                        Description = "Restricted highway zone for commercial vehicles during peak hours",
                        ShapeType = GeofenceShapeType.Circle,
                        GeofenceType = GeofenceType.RestrictedZone,
                        CenterLatitude = 31.2230m,
                        CenterLongitude = 75.7710m,
                        Radius = 1200m,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Geofence
                    {
                        Name = "Chandigarh IT Park Terminal",
                        Description = "Designated drop-off and parking terminal for passenger fleet",
                        ShapeType = GeofenceShapeType.Circle,
                        GeofenceType = GeofenceType.PermittedZone,
                        CenterLatitude = 30.7333m,
                        CenterLongitude = 76.7794m,
                        Radius = 2000m,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new Geofence
                    {
                        Name = "Delhi NCR Heavy Vehicle Restricted Zone",
                        Description = "Geofenced polygon restricting non-essential diesel freight during daylight hours",
                        ShapeType = GeofenceShapeType.Polygon,
                        GeofenceType = GeofenceType.RestrictedZone,
                        CenterLatitude = 28.6300m,
                        CenterLongitude = 77.2500m,
                        Radius = 0m,
                        PolygonCoordinates = JsonSerializer.Serialize(new double[][]
                        {
                            new[] { 28.7200, 77.1000 },
                            new[] { 28.7200, 77.2800 },
                            new[] { 28.5200, 77.2800 },
                            new[] { 28.5200, 77.1000 }
                        }),
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    }
                };

                await store.SeedGeofencesAsync(geofences);
                logger.LogInformation("Seeded 4 geofences");
            }

            // 8. Seed Sample Historical Telemetry & Trips
            if (!await store.AnyTripsAsync() && vehiclesList.Any())
            {
                var v1 = vehiclesList[0];
                var driver1 = driversList.FirstOrDefault();

                var trip1 = new Trip
                {
                    VehicleId = v1.Id,
                    DriverId = driver1?.Id,
                    StartLatitude = 30.9010m,
                    StartLongitude = 75.8573m,
                    EndLatitude = 31.3260m,
                    EndLongitude = 75.5762m,
                    StartedAt = DateTime.UtcNow.AddHours(-3),
                    EndedAt = DateTime.UtcNow.AddHours(-1),
                    TotalDistance = 61.5m,
                    AverageSpeed = 51.2m,
                    MaximumSpeed = 82.0m,
                    TripStatus = TripStatus.Completed,
                    FuelConsumed = 6.8m
                };
                await store.CreateTripAsync(trip1);

                // Telemetry history for route playback
                var telemetryPoints = new List<VehicleLocation>();
                var baseCoords = new[]
                {
                    (30.9010m, 75.8573m, 0m, 0m),
                    (30.9125m, 75.8520m, 45m, 320m),
                    (30.9250m, 75.8450m, 58m, 320m),
                    (30.9400m, 75.8380m, 62m, 320m),
                    (30.9650m, 75.8250m, 70m, 325m),
                    (31.0000m, 75.8050m, 75m, 330m),
                    (31.0450m, 75.7850m, 68m, 330m),
                    (31.1000m, 75.7600m, 72m, 330m),
                    (31.1400m, 75.7450m, 65m, 330m),
                    (31.1800m, 75.7300m, 60m, 335m),
                    (31.2230m, 75.7710m, 35m, 45m),
                    (31.2500m, 75.7400m, 55m, 310m),
                    (31.2800m, 75.6900m, 65m, 305m),
                    (31.3000m, 75.6300m, 58m, 290m),
                    (31.3260m, 75.5762m, 0m, 270m)
                };

                var timeCursor = DateTime.UtcNow.AddHours(-3);
                foreach (var (lat, lng, spd, hdg) in baseCoords)
                {
                    telemetryPoints.Add(new VehicleLocation
                    {
                        VehicleId = v1.Id,
                        Latitude = lat,
                        Longitude = lng,
                        Speed = spd,
                        Heading = hdg,
                        Altitude = 240m,
                        Accuracy = 5m,
                        RecordedAt = timeCursor,
                        Source = "Simulator",
                        IgnitionOn = spd > 0
                    });
                    timeCursor = timeCursor.AddMinutes(8);
                }

                await store.SeedVehicleLocationsAsync(telemetryPoints);
                logger.LogInformation("Seeded sample trip and {Count} telemetry points", telemetryPoints.Count);
            }

            // 9. Seed Alerts
            if (!await store.AnyAlertsAsync() && vehiclesList.Count > 1)
            {
                var alerts = new List<Alert>
                {
                    new Alert
                    {
                        VehicleId = vehiclesList[0].Id,
                        AlertType = AlertType.Overspeeding,
                        Severity = AlertSeverity.High,
                        Title = "Overspeeding Detected (88 km/h)",
                        Description = "Vehicle PB10AB1234 exceeded the safe corridor speed limit of 80 km/h on NH44.",
                        Latitude = 31.0000m,
                        Longitude = 75.8050m,
                        CreatedAt = DateTime.UtcNow.AddMinutes(-42),
                        IsAcknowledged = false
                    },
                    new Alert
                    {
                        VehicleId = vehiclesList[1].Id,
                        AlertType = AlertType.GeofenceEntry,
                        Severity = AlertSeverity.Medium,
                        Title = "Entered Ludhiana Logistics Hub",
                        Description = "Vehicle PB08CD5678 entered designated hub perimeter at Gate 3.",
                        Latitude = 30.9010m,
                        Longitude = 75.8573m,
                        CreatedAt = DateTime.UtcNow.AddHours(-1),
                        IsAcknowledged = true,
                        AcknowledgedBy = "admin@fleetvision.com",
                        AcknowledgedAt = DateTime.UtcNow.AddMinutes(-30)
                    },
                    new Alert
                    {
                        VehicleId = vehiclesList[2].Id,
                        AlertType = AlertType.MaintenanceDue,
                        Severity = AlertSeverity.Low,
                        Title = "Preventive Service Due Soon",
                        Description = "Vehicle HR26EF9012 is within 5 days of scheduled 20,000 km brake inspection.",
                        Latitude = 30.7333m,
                        Longitude = 76.7794m,
                        CreatedAt = DateTime.UtcNow.AddHours(-5),
                        IsAcknowledged = false
                    }
                };

                await store.SeedAlertsAsync(alerts);
                logger.LogInformation("Seeded 3 initial alerts");
            }

            // 10. Seed Maintenance Records
            if (!await store.AnyMaintenanceRecordsAsync() && vehiclesList.Any())
            {
                var maintenance = new List<MaintenanceRecord>
                {
                    new MaintenanceRecord
                    {
                        VehicleId = vehiclesList[0].Id,
                        MaintenanceType = "Synthetic Oil & Filter Replacement",
                        Description = "Routine 15,000 km engine maintenance service and multipoint inspection",
                        Cost = 4500m,
                        ServiceDate = DateTime.UtcNow.AddDays(-20),
                        NextServiceDate = DateTime.UtcNow.AddMonths(4),
                        OdometerReading = 14850m,
                        Status = MaintenanceStatus.Completed
                    },
                    new MaintenanceRecord
                    {
                        VehicleId = vehiclesList[1].Id,
                        MaintenanceType = "Air Brake Pad & Drum Overhaul",
                        Description = "Front and rear pneumatic brake pad replacement for heavy truck",
                        Cost = 12800m,
                        ServiceDate = DateTime.UtcNow.AddDays(-10),
                        NextServiceDate = DateTime.UtcNow.AddMonths(3),
                        OdometerReading = 48200m,
                        Status = MaintenanceStatus.Completed
                    },
                    new MaintenanceRecord
                    {
                        VehicleId = vehiclesList[9].Id,
                        MaintenanceType = "Suspension Bushing & Alignment",
                        Description = "Quarterly alignment and bushing service for executive sedan",
                        Cost = 3500m,
                        ServiceDate = DateTime.UtcNow.AddDays(-2),
                        NextServiceDate = DateTime.UtcNow.AddMonths(3),
                        OdometerReading = 22100m,
                        Status = MaintenanceStatus.Scheduled
                    }
                };

                await store.SeedMaintenanceRecordsAsync(maintenance);
                logger.LogInformation("Seeded 3 maintenance records");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding database");
            throw;
        }
    }
}
