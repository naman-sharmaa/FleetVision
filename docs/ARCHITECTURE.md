# FleetVision System Architecture

## 1. Architectural Overview & Design Principles

FleetVision is designed as an enterprise-grade, real-time telemetry processing and fleet intelligence platform built on **ASP.NET Core (.NET 8 LTS)** using **Clean Architecture** principles.

```mermaid
graph TD
    UI[Browser Clients<br>Leaflet.js / SignalR / Canvas] -->|HTTP / WS| Web[FleetVision.Web<br>MVC Controllers & REST APIs]
    Web -->|Calls| App[FleetVision.Application<br>Telemetry Engine, Simulator, Services]
    App -->|Defines Contracts & DTOs| Core[FleetVision.Core<br>Domain Entities, Enums, Interfaces]
    Web -->|Uses Contracts| Core
    Infra[FleetVision.Infrastructure<br>EF Core, SQL Server / SQLite, Seeder] -->|Implements Contracts| Core
    App -->|Uses Db Context via Interface| Infra
```

### Core Design Principles:
1. **Separation of Concerns:** Business logic is isolated from web presentation and persistence frameworks.
2. **Dependency Inversion:** High-level policy modules (`Application`) depend on abstractions (`Interfaces`), while persistence (`Infrastructure`) and controllers (`Web`) supply implementations.
3. **Thin Controllers:** Controllers only deserialize requests, invoke application services, and return DTOs or ViewModels.
4. **Single Source of Truth for Telemetry:** Both physical GPS hardware (via `X-API-KEY` authenticated REST endpoints) and the internal OpenStreetMap simulation engine feed into the same `ITelemetryProcessingService` pipeline.
5. **Real-Time Push Architecture:** Telemetry broadcasts are pushed instantly to connected operators via SignalR WebSockets without client polling.

---

## 2. Project Solution Structure

```
FleetVision/
├── FleetVision.sln
├── src/
│   ├── FleetVision.Core/                   # Pure domain models & contracts
│   │   ├── Entities/                       # Vehicle, Driver, Trip, Geofence, Alert, etc.
│   │   ├── Enums/                          # VehicleType, AlertSeverity, GeofenceShapeType, etc.
│   │   ├── DTOs/                           # API Transfer Objects (Telemetry, Ingest, Simulator)
│   │   └── Interfaces/                     # Domain contracts
│   │
│   ├── FleetVision.Application/            # Business & Orchestration Logic
│   │   ├── BackgroundServices/             # GpsSimulationBackgroundService (IHostedService)
│   │   ├── Hubs/                           # VehicleTrackingHub (SignalR WebSockets)
│   │   ├── Interfaces/                     # ITelemetryProcessingService, IOsrmRoutingService, etc.
│   │   └── Services/                       # TelemetryProcessingService, GpsSimulationManager, OsrmRoutingService
│   │
│   ├── FleetVision.Infrastructure/         # Data Access & Identity
│   │   ├── Data/                           # ApplicationDbContext, DatabaseConfigurationExtensions, DbSeeder
│   │   └── Identity/                       # ASP.NET Core Identity integration
│   │
│   └── FleetVision.Web/                    # Presentation Layer
│       ├── Controllers/                    # MVC Controllers (Dashboard, Vehicles, Trips, etc.)
│       ├── Controllers/Api/                # REST Controllers (VehiclesApi, TrackingApi, SimulatorApi, etc.)
│       ├── Views/                          # Razor views (.cshtml) with Bootstrap 5
│       ├── ViewModels/                     # Strongly-typed view models
│       ├── wwwroot/                        # Static assets (Leaflet, Chart.js, SweetAlert2, 3D BMW M6 frames)
│       └── Program.cs                      # Dependency Injection & Middleware Pipeline
│
└── tests/
    ├── FleetVision.UnitTests/              # 12 Unit tests (Math, Geofencing, Enums, DTOs)
    └── FleetVision.IntegrationTests/       # 10 Integration tests (TestServer, API endpoints, Auth)
```

---

## 3. Real-Time Telemetry Dataflow

The diagram below illustrates how telemetry moves from an incoming device or the simulator to the browser map:

```mermaid
sequenceDiagram
    autonumber
    actor DriverDevice as Physical GPS Device / Simulator
    participant API as TelemetryApiController
    participant Service as TelemetryProcessingService
    participant DB as ApplicationDbContext (EF Core)
    participant Hub as VehicleTrackingHub (SignalR)
    actor Browser as Fleet Operator Browser (Leaflet)

    DriverDevice->>API: POST /api/telemetry/ingest (Payload + X-API-KEY)
    API->>Service: ProcessTelemetryAsync(dto)
    
    rect rgb(240, 248, 255)
        note over Service: 1. Validate vehicle existence<br>2. Calculate bearing & speed delta<br>3. Haversine distance check<br>4. Geofence collision test (Ray-Casting)<br>5. Speed violation evaluation
    end

    Service->>DB: Save VehicleLocation & Update Vehicle State
    Service->>Hub: Broadcast 'ReceiveTelemetry' via SignalR
    opt Geofence or Speed Alert Triggered
        Service->>DB: Save Alert Record
        Service->>Hub: Broadcast 'ReceiveAlert' via SignalR
    end

    Hub-->>Browser: Real-time WebSocket packet
    Browser->>Browser: Update Leaflet Marker with requestAnimationFrame
```

---

## 4. Geofencing Algorithms

FleetVision supports two mathematical geofencing models implemented in `TelemetryProcessingService`:

### A. Circular Geofences (Haversine Formula)
Calculates the great-circle distance between the vehicle position $(lat_1, lon_1)$ and the circle center $(lat_2, lon_2)$:

$$a = \sin^2\left(\frac{\Delta lat}{2}\right) + \cos(lat_1) \cdot \cos(lat_2) \cdot \sin^2\left(\frac{\Delta lon}{2}\right)$$
$$c = 2 \cdot \text{atan2}\left(\sqrt{a}, \sqrt{1-a}\right)$$
$$d = R \cdot c \quad (\text{where } R = 6,371,000 \text{ meters})$$

If $d \le \text{Radius}$, the vehicle is inside the geofence.

### B. Polygonal Geofences (Ray-Casting Algorithm)
Determines whether a coordinate lies within an arbitrary polygon:
A horizontal ray is cast from the point toward positive infinity. The number of intersections with polygon edges is counted:
- **Odd intersections:** The vehicle is inside the polygon.
- **Even intersections:** The vehicle is outside the polygon.

Boundary transitions trigger `GeofenceEntry` or `GeofenceExit` alerts automatically.

---

## 5. Security & Identity Architecture

1. **Identity Framework:** ASP.NET Core Identity with PBKDF2 with HMAC-SHA256 password hashing.
2. **Role-Based Access Control (RBAC):**
   - `Admin`: Full access to fleet configuration, vehicle CRUD, simulation engine controls, and geofence authoring.
   - `Driver`: Access restricted to assigned vehicle telemetry, personal trip history, and driver profile.
3. **Anti-CSRF Tokens:** All state-modifying POST/PUT/DELETE web requests enforce ASP.NET Core `[ValidateAntiForgeryToken]`.
4. **Hardware Device Security:** Ingestion endpoint `/api/telemetry/ingest` requires an `X-API-KEY` matching the system configuration.
5. **Session Safety:** Secure HTTP-only cookies with sliding expiration and `SameSite=Lax` cookie policy.

---

## 6. Frontend Architecture & High-Performance Rendering

1. **Leaflet.js Map Engine:** Uses OpenStreetMap vector tiles. Marker updates use custom SVG vehicle icons with direct CSS rotate transforms (`transform: rotate(${heading}deg)`).
2. **Animation Smoothing:** When telemetry updates arrive via SignalR, marker coordinates are smoothly interpolated using browser `requestAnimationFrame` loops rather than instantaneous jumps.
3. **Interactive 3D BMW M6 Canvas:**
   - 300 sequential HD video frames loaded asynchronously into memory.
   - Rendered onto an HTML5 `<canvas>` at 60 FPS.
   - Interactive pointer drag physics allows 360-degree interactive vehicle inspection on the authentication and landing screens.
4. **Dark/Light Mode Theme Engine:** Dual CSS custom property theme tokens toggled via navbar with `localStorage` persistence.
