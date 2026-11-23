# FleetVision Database Setup Guide

## 1. Overview & Dual-Database Support

FleetVision uses **Entity Framework Core 8 Code-First** with dual database provider support:

1. **Microsoft SQL Server (Production Default):** Configured for enterprise environments with full transactional clustering and high-concurrency indexing.
2. **SQLite (Zero-Configuration Fallback):** Configured automatically on Unix/macOS or environments where local SQL Server instances are absent. This allows the application and test suites to build, run, and pass immediately out of the box.

---

## 2. Configuration (`appsettings.json`)

Database provider selection is controlled via `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=FleetVisionDb;Trusted_Connection=True;MultipleActiveResultSets=true",
    "SqliteConnection": "Data Source=fleetvision.db"
  },
  "FleetVisionSettings": {
    "DatabaseProvider": "SqlServer",
    "DeviceApiKey": "FV-DEVICE-KEY-DEMO-2026"
  }
}
```

### Auto-Fallback Behavior:
In `DatabaseConfigurationExtensions.cs`, if `DatabaseProvider` is set to `"SqlServer"` but the target SQL Server host is unavailable during initial connection or on macOS/Linux hosts without SQL Server installed, FleetVision automatically boots with `SqliteConnection` (`fleetvision.db`), ensuring zero downtime or setup hurdles.

To explicitly force SQLite on any platform:
```json
"FleetVisionSettings": {
  "DatabaseProvider": "Sqlite"
}
```

---

## 3. Entity Framework Core Migrations

If modifying domain entities in `src/FleetVision.Core/Entities/`, run standard EF Core tooling commands from the solution root:

### Add a New Migration:
```bash
dotnet ef migrations add <MigrationName> \
  --project src/FleetVision.Infrastructure \
  --startup-project src/FleetVision.Web
```

### Apply Migrations to Target Database:
```bash
dotnet ef database update \
  --project src/FleetVision.Infrastructure \
  --startup-project src/FleetVision.Web
```

---

## 4. Automated Database Seeding

FleetVision automatically seeds foundational data on application startup via `DbSeeder.SeedAsync()` in `Program.cs`.

### Seeded Data Highlights:

#### 1. Identity Roles & Accounts:
- **Roles:** `Admin`, `Driver`
- **Default Administrator:**
  - **Email:** `admin@fleetvision.com`
  - **Password:** `Admin@123456`
  - **Role:** `Admin`
- **Driver Accounts (5 Accounts):**
  - `driver1@fleetvision.com` through `driver5@fleetvision.com`
  - **Password:** `Driver@123456`
  - **Role:** `Driver`

#### 2. Fleet Vehicles (10 Active Units with Indian Registrations):
- `PB10AB1234` – Freightliner Cascadia 2024 (Heavy Duty Truck)
- `PB08CD5678` – Volvo FH16 (Heavy Duty Truck)
- `HR26EF9012` – Eicher Pro 3015 (Medium Duty Truck)
- `DL01GH3456` – Tata Prima 5530 (Heavy Duty Truck)
- `CH01IJ7890` – Ashok Leyland 4220 (Container Carrier)
- `MH02KL2345` – BharatBenz 2823C (Tipper Truck)
- `KA03MN6789` – Tata 407 Gold (Delivery Van)
- `UP14OP0123` – Mahindra Bolero Maxi (Pickup Van)
- `RJ14QR4567` – Isuzu D-Max V-Cross (Utility Vehicle)
- `TS09ST8901` – Force Traveller Monobus (Transport Bus)

#### 3. Real Geofences:
- **Ludhiana Logistics Hub** (Circular, 1500m radius)
- **Ambala Freight Terminal** (Circular, 1200m radius)
- **Chandigarh Airport Cargo Zone** (Circular, 1000m radius)
- **Delhi NCR Outer Ring Transit Corridor** (Polygon shape)

#### 4. Historical Telemetry & Trips:
- Pre-populated historical trip logs with realistic start/end waypoints, average speeds, and fuel consumption for immediate dashboard analytics demonstration.

---

## 5. Database Schema & Performance Tuning

### High-Volume Indexing:
- `VehicleLocations`: Clustered composite index on `(VehicleId, RecordedAt DESC)` for sub-millisecond real-time lookups and historical breadcrumb queries.
- `Trips`: Indexes on `(VehicleId, StartedAt)` and `(DriverId, StartedAt)`.
- `Alerts`: Filtered index on `(IsAcknowledged, CreatedAt DESC)` for instant unacknowledged incident retrieval.

### Decimal Precision:
- Geographic coordinates (`Latitude`, `Longitude`): `decimal(18,6)` providing accuracy within 0.11 meters.
- Speed, Fuel, Distance metrics: `decimal(10,2)`.
