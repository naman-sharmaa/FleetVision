# FleetVision: Real-Time Vehicle Tracking & Fleet Intelligence System
## Comprehensive Technical Project Report & System Documentation

---

**Document Control:**
- **Project Name:** FleetVision – Real-Time Vehicle Tracking System
- **Classification:** Enterprise Technical Engineering Report / Final Project Submission
- **Version:** 1.0 (Production-Ready)
- **Framework & Language:** ASP.NET Core 8.0 LTS | C# 12 | Entity Framework Core 8
- **Date:** November 2026

---

# Page 1: Project Overview & Executive Summary

## 1.1 Executive Abstract
Modern transportation logistics and fleet-dependent enterprises face critical challenges regarding vehicle visibility, operational route adherence, safety compliance, and fuel economy. **FleetVision** is an enterprise-grade, full-stack real-time fleet intelligence and telematics management platform built entirely within the Microsoft .NET ecosystem.

FleetVision provides live sub-second GPS tracking, automated journey logging, geofencing boundary detection, proactive incident alerting, vehicle maintenance scheduling, and historical journey replay. A core innovation of FleetVision is its **Server-Driven Live GPS Simulator**, which generates authentic vehicle kinematics along genuine OpenStreetMap (OSRM) highway corridors without requiring physical GPS hardware for testing or demonstration. For production deployment, the platform exposes secure, authenticated REST telemetry endpoints ready to ingest telemetry streams from physical industrial IoT devices (e.g., Teltonika, Queclink, Concox) and in-vehicle mobile applications.

```mermaid
mindmap
  root((FleetVision))
    Live Monitoring
      Sub-second SignalR Push
      Leaflet & OpenStreetMap
      Heading Rotation & Smooth Interpolation
    Simulation & Ingestion
      Server-Side IHostedService
      OSRM Real Highway Corridors
      Hardware Ingestion X-API-KEY
    Spatial Intelligence
      Haversine Circle Geofence
      Ray-Casting Polygon Geofence
      Speed Anomaly Triggers
    Analytics & Operations
      Trip Auto-Lifecycle
      Historical Polyline Scrubbing
      Chart.js Fleet KPIs & CSV Export
```

## 1.2 Problem Statement
Commercial fleet managers typically struggle with four core operational hurdles:
1. **Information Asymmetry:** Inability to pinpoint vehicle locations, ignition statuses, and driver activities during transit in real time.
2. **Security & Route Deviations:** Unauthorized route departures, unscheduled detours, and access into restricted commercial zones without immediate notification.
3. **Safety & Asset Deterioration:** Reckless driving behaviors (severe overspeeding, prolonged engine idling) leading to excessive fuel consumption and premature mechanical wear.
4. **Disjointed Telematics Hardware Testing:** Enterprise software development and testing are traditionally hindered by the unavailability of physical IoT trackers, leading to fragile frontend-only mockups that fail under real-world load.

## 1.3 Key Objectives & Scope
- **Centralized Command Platform:** Single-pane-of-glass dashboard providing operational KPIs, status distributions, active incidents, and live tracking radar.
- **Hardware-Agnostic Telemetry Pipeline:** Standardized JSON telemetry schema supporting both server-side simulated vehicles and field IoT telematics units with equal fidelity.
- **Sub-Second Real-Time Streaming:** Zero-polling WebSocket architecture utilizing ASP.NET Core SignalR for instantaneous marker interpolation, bearing adjustments, and alert broadcasts.
- **Spatial Boundary Intelligence:** Mathematical point-in-polygon and circular geofencing evaluating vehicle coordinates upon every telemetry packet.
- **Interactive Visual Engineering:** HTML5 Canvas sequence player rendering a 300-frame interactive 3D vehicle inspection model (BMW M6) at 60 FPS with pointer drag physics.

## 1.4 Technology Stack Matrix

| Layer | Technology | Version | Purpose |
| :--- | :--- | :--- | :--- |
| **Backend Framework** | ASP.NET Core (.NET 8 LTS) | 8.0.11 | High-throughput web server & REST API runtime |
| **Programming Language**| C# | 12.0 | Strongly-typed business logic & mathematical modeling |
| **Persistence / ORM** | Entity Framework Core | 8.0.11 | Code-First database mapping & LINQ query translation |
| **Database Engines** | MS SQL Server / SQLite | 2022 / 3.x | Enterprise relational storage with zero-config fallback |
| **Real-Time Messaging** | ASP.NET Core SignalR | 8.0.11 | Bidirectional WebSockets / Server-Sent Events hub |
| **Background Services** | `IHostedService` / `BackgroundService`| 8.0.0 | High-frequency GPS simulation clock (1000ms ticks) |
| **Identity & Security** | ASP.NET Core Identity | 8.0.11 | PBKDF2 HMAC-SHA256 authentication & RBAC |
| **Mapping Engine** | Leaflet.js | 1.9.4 | Interactive vector mapping & animated polyline replay |
| **Cartography Provider**| OpenStreetMap (OSM) | Tile 2.0 | Open vector geographic cartography & tile rendering |
| **Routing Intelligence**| Open Source Routing Machine (OSRM)| v5 | Road-network shortest path highway coordinates |
| **Data Visualization** | Chart.js | 4.4.1 | Canvas fleet analytics, doughnuts, and histograms |
| **UI Framework** | Bootstrap | 5.3.3 | Enterprise responsive grid & dark/light theme engine |

---

# Page 2: System Architecture & Design

## 2.1 Clean Architecture Model
FleetVision adheres strictly to **Clean Architecture** (Onion/Hexagonal) patterns, ensuring strict separation of concerns, testability, and framework independence. Dependencies point inwards towards the Domain Core:

```mermaid
graph TD
    subgraph UI_Client["Presentation & Client Layer"]
        Browser["Browser Clients (Leaflet.js, Chart.js, SignalR JS)"]
    end

    subgraph Web_Layer["FleetVision.Web (Presentation)"]
        MVC["MVC Controllers (Dashboard, Vehicles, Trips, etc.)"]
        API["REST API Controllers (Telemetry, Simulator, Tracking)"]
        Views["Razor Views (.cshtml) & Theme Engine"]
    end

    subgraph App_Layer["FleetVision.Application (Business Logic)"]
        TelemetryService["TelemetryProcessingService"]
        SimManager["GpsSimulationManager"]
        BgService["GpsSimulationBackgroundService (IHostedService)"]
        Hub["VehicleTrackingHub (SignalR WebSockets)"]
        Osrm["OsrmRoutingService (HTTP Client)"]
    end

    subgraph Core_Layer["FleetVision.Core (Domain Entities)"]
        Entities["Vehicle, Driver, Trip, Geofence, Alert, etc."]
        Enums["VehicleType, AlertSeverity, GeofenceShapeType"]
        DTOs["TelemetryDto, IngestDto, SimulatorDto"]
        Interfaces["ITelemetryProcessingService, IOsrmRoutingService"]
    end

    subgraph Infra_Layer["FleetVision.Infrastructure (Persistence)"]
        EF["ApplicationDbContext (EF Core)"]
        Config["Entity Fluent Configurations"]
        Identity["ASP.NET Core Identity Stores"]
        Seeder["DbSeeder (Seed Data Generator)"]
    end

    Browser -->|HTTPS / WSS| Web_Layer
    Web_Layer --> App_Layer
    Web_Layer --> Core_Layer
    App_Layer --> Core_Layer
    Infra_Layer --> Core_Layer
    App_Layer -.->|Invokes Db via Interface| Infra_Layer
```

### Architectural Responsibilities:
1. **FleetVision.Core**: Completely decoupled from persistence frameworks and web presentation. Holds pure domain entities, domain enums, transfer DTOs, and interface contracts.
2. **FleetVision.Application**: Contains the application logic, telemetry ingestion pipeline, geofence collision tests, mathematical heading formulas, OSRM routing HTTP integration, and SignalR hub handlers.
3. **FleetVision.Infrastructure**: Implements data access via EF Core `ApplicationDbContext`. Manages SQL Server connection configurations, automatic SQLite cross-platform fallback, decimal coordinate precisions, and automated seeding.
4. **FleetVision.Web**: Manages HTTP request pipelines, Identity cookie authentication, MVC Razor views, REST endpoints, and client-side assets (Leaflet map engine, 3D BMW M6 Canvas renderer).

## 2.2 Telemetry Ingestion & Broadcast Pipeline
Every telemetry packet—whether generated by the internal simulation engine or an external IoT device—undergoes a deterministic 6-stage ingestion sequence:

```mermaid
sequenceDiagram
    autonumber
    actor Source as GPS IoT Device / Simulator Engine
    participant API as TelemetryApiController
    participant Engine as TelemetryProcessingService
    participant Geofence as Spatial Analysis (Haversine/Raycast)
    participant DB as ApplicationDbContext (EF Core)
    participant Hub as VehicleTrackingHub (SignalR)
    actor Operator as Fleet Operations Console

    Source->>API: POST /api/telemetry/ingest (Payload + X-API-KEY)
    API->>Engine: ProcessTelemetryAsync(dto)
    Note over Engine: Stage 1: Validate Vehicle Existence & Coordinates
    Engine->>Geofence: Stage 2: Evaluate Geofence Boundary Crossings
    Geofence-->>Engine: Returns Entry/Exit Transitions
    Note over Engine: Stage 3: Speed & Idle Anomaly Checks
    Engine->>DB: Stage 4: Persist VehicleLocation & Update Vehicle State
    opt Transition or Speed Breach Detected
        Engine->>DB: Persist New Alert Record
        Engine->>Hub: Broadcast 'ReceiveAlert' (Payload)
    end
    Engine->>Hub: Stage 5: Broadcast 'ReceiveTelemetry' (Live Coordinates)
    Hub-->>Operator: WebSockets Real-Time Push
    Note over Operator: Stage 6: Marker Ease-Out Interpolation (60 FPS)
```

## 2.3 Security & Role-Based Access Control (RBAC)
- **Identity Authentication:** Built on ASP.NET Core Identity with password hashing via PBKDF2 with HMAC-SHA256, lockout thresholds, and cryptographic session cookies (`SameSite=Lax`, `HttpOnly=true`).
- **Authorization Roles:**
  - `Admin`: Full permissions across vehicle and driver management, geofence authoring, system configuration, GPS simulation controls, and analytics.
  - `Driver`: Scoped access strictly restricted to the assigned vehicle telemetry, personal trip history, and profile management.
- **Device Authentication:** Hardware telematics ingestion endpoint (`/api/telemetry/ingest`) enforces validation of a secure token via the `X-API-KEY` request header (`FV-DEVICE-KEY-DEMO-2026`).
- **CSRF Safeguards:** All state-modifying POST/PUT/DELETE web endpoints validate cryptographic Anti-Forgery Tokens (`[ValidateAntiForgeryToken]`).

---

# Page 3: Database Design & Data Modeling

## 3.1 Entity-Relationship Architecture
The relational database design maintains Boyce-Codd Normal Form (BCNF) while optimizing for high-frequency GPS coordinate inserts and rapid spatial time-series retrieval:

```mermaid
erDiagram
    ApplicationUser ||--o{ Driver : "operates as"
    Driver ||--o| Vehicle : "assigned to"
    Vehicle ||--o{ VehicleLocation : "generates telemetry"
    Vehicle ||--o{ Trip : "records journeys"
    Driver ||--o{ Trip : "conducts journeys"
    Vehicle ||--o{ Alert : "triggers incidents"
    Vehicle ||--o{ MaintenanceRecord : "undergoes service"
    Vehicle ||--o| SimulatorConfiguration : "configured by"
    SavedRoute ||--o{ SimulatorConfiguration : "traversed by"

    ApplicationUser {
        string Id PK
        string FullName
        string Email
        string PhoneNumber
        bool IsActive
        datetime CreatedAt
    }

    Vehicle {
        int Id PK
        string VehicleNumber UK
        string VehicleName
        string VehicleType
        string RegistrationNumber
        decimal CurrentFuelLevel
        decimal MaximumSpeed
        string Status
        decimal LastLatitude
        decimal LastLongitude
        decimal LastKnownSpeed
        decimal LastHeading
        datetime LastTelemetryAt
    }

    Driver {
        int Id PK
        string UserId FK
        string LicenseNumber
        datetime LicenseExpiry
        int AssignedVehicleId FK
        string EmploymentStatus
    }

    VehicleLocation {
        long Id PK
        int VehicleId FK
        decimal Latitude
        decimal Longitude
        decimal Speed
        decimal Heading
        decimal Altitude
        bool IgnitionOn
        datetime RecordedAt
        string Source
    }

    Trip {
        long Id PK
        int VehicleId FK
        int DriverId FK
        decimal StartLatitude
        decimal StartLongitude
        decimal EndLatitude
        decimal EndLongitude
        datetime StartedAt
        datetime EndedAt
        decimal TotalDistance
        decimal AverageSpeed
        decimal MaximumSpeed
        decimal FuelConsumed
        string TripStatus
    }

    Geofence {
        int Id PK
        string Name
        string Description
        string ShapeType
        decimal CenterLatitude
        decimal CenterLongitude
        decimal Radius
        string PolygonCoordinates
        bool IsActive
    }

    Alert {
        long Id PK
        int VehicleId FK
        string AlertType
        string Severity
        string Title
        string Description
        decimal Latitude
        decimal Longitude
        bool IsAcknowledged
        datetime CreatedAt
    }

    MaintenanceRecord {
        int Id PK
        int VehicleId FK
        string MaintenanceType
        decimal Cost
        datetime ServiceDate
        datetime NextServiceDate
        decimal OdometerReading
        string Status
    }
```

## 3.2 Schema Table Specifications & Column Dictionary

### 1. `Vehicles` Table
Stores physical and operational specifications of the fleet.
- `Id` (INT, PK, Identity): Unique vehicle key.
- `VehicleNumber` (NVARCHAR(50), NOT NULL, UNIQUE): Unique identifier (e.g. `PB10AB1234`).
- `VehicleType` (NVARCHAR(50)): Classification (`HeavyDutyTruck`, `DeliveryVan`, `TransportBus`, etc.).
- `FuelCapacity` & `CurrentFuelLevel` (DECIMAL(10,2)): Tank capacity and current liters.
- `LastLatitude` & `LastLongitude` (DECIMAL(18,6)): High-precision coordinate cache.
- `LastKnownSpeed` & `LastHeading` (DECIMAL(10,2)): Speed in km/h and bearing angle in degrees ($0^{\circ}$ to $360^{\circ}$).
- `Status` (NVARCHAR(20)): Current operational state (`Moving`, `Idle`, `Offline`, `InMaintenance`).

### 2. `VehicleLocations` Table (Time-Series Telemetry Store)
Stores immutable GPS breadcrumbs recorded from vehicles and simulators.
- `Id` (BIGINT, PK, Identity): Primary key.
- `VehicleId` (INT, FK -> `Vehicles.Id`): Associated vehicle.
- `Latitude` & `Longitude` (DECIMAL(18,6)): Geographic WGS84 coordinate.
- `Speed` (DECIMAL(10,2)): Ground speed in km/h.
- `Heading` (DECIMAL(10,2)): Direction angle relative to True North.
- `IgnitionOn` (BIT): Onboard ignition circuit state.
- `RecordedAt` (DATETIME2, NOT NULL): UTC timestamp of GPS measurement.
- `Source` (NVARCHAR(20)): Origin identifier (`Simulator` / `Device`).

### 3. `Trips` Table
Captures completed and active transit journeys.
- `Id` (BIGINT, PK, Identity): Primary trip key.
- `VehicleId` & `DriverId` (INT, FKs): Vehicle and driver performing the trip.
- `StartedAt` & `EndedAt` (DATETIME2): Departure and arrival timestamps.
- `TotalDistance` (DECIMAL(10,2)): Accumulated kilometers traversed.
- `AverageSpeed` & `MaximumSpeed` (DECIMAL(10,2)): Velocity performance statistics.
- `FuelConsumed` (DECIMAL(10,2)): Estimated liters consumed based on vehicle powertrain.
- `TripStatus` (NVARCHAR(20)): State (`InProgress`, `Completed`, `Cancelled`).

### 4. `Geofences` Table
Stores spatial containment rules.
- `Id` (INT, PK): Geofence identifier.
- `Name` (NVARCHAR(100)): Human-readable label (e.g., `Ludhiana Logistics Hub`).
- `ShapeType` (NVARCHAR(20)): Geometry model (`Circle` or `Polygon`).
- `CenterLatitude` & `CenterLongitude` (DECIMAL(18,6)): Geographic anchor point.
- `Radius` (DECIMAL(10,2)): Circular radius in meters.
- `PolygonCoordinates` (NVARCHAR(MAX)): JSON-serialized boundary vertices `[[lat,lon],...]`.
- `IsActive` (BIT): Dynamic enforcement switch.

## 3.3 Indexing & Performance Optimizations
- **Composite Telemetry Index:** `IX_VehicleLocations_VehicleId_RecordedAt` on `(VehicleId, RecordedAt DESC)` ensures sub-millisecond execution for both real-time latest-coordinate lookups and historical route playback breadcrumb extractions.
- **Active Incident Index:** Filtered index on `Alerts(IsAcknowledged, CreatedAt DESC)` allows instant loading of unresolved critical incidents.
- **Coordinate Precision Standard:** Coordinates are stored as `DECIMAL(18,6)` providing geographic resolution to approximately $0.111\text{ meters}$, eliminating floating-point rounding errors typical of IEEE 754 float types.

---

# Page 4: Core Algorithms, Mathematical Formulations & GPS Simulation

## 4.1 Server-Driven Live GPS Simulation Engine
The simulation engine runs continuously as an ASP.NET Core `BackgroundService` (`GpsSimulationBackgroundService`), emitting synthetic telemetry once per second ($1000\text{ ms}$). 

### Routing Extrapolation Architecture:
1. **OSRM Route Client (`OsrmRoutingService`):** Queries the OpenStreetMap Open Source Routing Machine HTTP API using source and destination coordinate pairs:
   $$\text{URL} = \text{https://router.project-osrm.org/route/v1/driving/}lon_1,lat_1;lon_2,lat_2\text{?overview=full\&geometries=geojson}$$
2. **Deterministic Geometric Road Fallback:** If external internet routing is unreachable, the engine falls back to pre-calculated, verified Indian highway waypoints (GT Road NH-44, Delhi Outer Ring, Mumbai Western Express, Bengaluru Electronic City).
3. **Speed Multipliers:** Traversal increments are scaled via multiplier $M \in \{1, 2, 5, 10\}$:
   $$\Delta \text{Index} = \max(1, \lfloor M \rfloor)$$
   This allows operators to verify cross-state trips spanning $120\text{ km}$ in under $3\text{ minutes}$.

## 4.2 Spherical Trigonometry & Vehicle Bearing
Vehicle orientation (heading angle $\theta$) relative to True North is calculated dynamically between consecutive waypoints $P_1(lat_1, lon_1)$ and $P_2(lat_2, lon_2)$ converted to radians:

$$\Delta lon = lon_2 - lon_1$$
$$x = \cos(lat_1) \cdot \sin(lat_2) - \sin(lat_1) \cdot \cos(lat_2) \cdot \cos(\Delta lon)$$
$$y = \sin(\Delta lon) \cdot \cos(lat_2)$$
$$\theta_{\text{rad}} = \text{atan2}(y, x)$$
$$\theta_{\text{deg}} = (\theta_{\text{rad}} \cdot \frac{180}{\pi} + 360) \pmod{360}$$

This heading degree is pushed to the client and applied directly to custom SVG vehicle markers using CSS transform matrix rotation (`transform: rotate(${heading}deg)`).

```mermaid
graph LR
    P1["Point 1 (lat1, lon1)"] -->|Spherical Delta| BearingCalc["Bearing Math: atan2(y, x)"]
    P2["Point 2 (lat2, lon2)"] --> BearingCalc
    BearingCalc --> Deg["Normalize to 0° - 360°"]
    Deg --> Hub["Broadcast via SignalR"]
    Hub --> Marker["Leaflet SVG Marker CSS Rotate"]
```

## 4.3 Geofencing Detection Algorithms
FleetVision implements two separate mathematical spatial containment models:

### Model A: Circular Geofence (Haversine Formula)
To determine whether vehicle coordinate $(lat_v, lon_v)$ lies within a circular zone centered at $(lat_c, lon_c)$ with radius $R_{\text{zone}}$:

$$\Delta lat = lat_v - lat_c, \quad \Delta lon = lon_v - lon_c$$
$$a = \sin^2\left(\frac{\Delta lat}{2}\right) + \cos(lat_c) \cdot \cos(lat_v) \cdot \sin^2\left(\frac{\Delta lon}{2}\right)$$
$$c = 2 \cdot \text{atan2}\left(\sqrt{a}, \sqrt{1-a}\right)$$
$$d = R_{\text{earth}} \cdot c \quad (\text{where } R_{\text{earth}} = 6,371,000 \text{ meters})$$

$$\text{Containment Condition: } d \le R_{\text{zone}}$$

### Model B: Polygonal Geofence (Ray-Casting Point-in-Polygon Algorithm)
For arbitrary polygonal geofences with vertices $V_0, V_1, \dots, V_{n-1}$, a horizontal ray is cast from point $P(lat_v, lon_v)$ extending along the positive longitude axis toward infinity. The number of intersections $I$ between the ray and polygon line segments $(V_i, V_{i+1})$ is evaluated:

$$\text{Intersection exists iff } (V_{i.lat} > lat_v) \ne (V_{j.lat} > lat_v) \land \left(lon_v < \frac{V_{j.lon} - V_{i.lon}}{V_{j.lat} - V_{i.lat}} \cdot (lat_v - V_{i.lat}) + V_{i.lon}\right)$$

- If $I \equiv 1 \pmod 2$ (odd intersections): Point is **Inside** the geofence.
- If $I \equiv 0 \pmod 2$ (even intersections): Point is **Outside** the geofence.

### State Transition Engine:
Transitions between `Inside` and `Outside` states are tracked in an in-memory containment dictionary. When a vehicle crosses a boundary, an alert event (`GeofenceEntry` or `GeofenceExit`) is triggered and immediately broadcast via SignalR.

```mermaid
stateDiagram-v2
    [*] --> Outside
    Outside --> Inside : Ray-cast odd / Dist <= Radius\n[Trigger 'GeofenceEntry' Alert]
    Inside --> Outside : Ray-cast even / Dist > Radius\n[Trigger 'GeofenceExit' Alert]
    Inside --> Inside : Telemetry within boundary\n[Normal Tracking]
    Outside --> Outside : Telemetry outside boundary\n[Normal Tracking]
```

## 4.4 Automated Trip Lifecycle Engine
1. **Trip Initialization:** A new trip is auto-instantiated when a vehicle transitions from stationary ($0\text{ km/h}$) to moving ($> 5\text{ km/h}$) with ignition on.
2. **Cumulative Distance Accumulation:** At each telemetry update, the delta distance $d$ is added to `Trip.TotalDistance`.
3. **Metric Calculation:**
   $$\text{AverageSpeed} = \frac{\sum \text{Speeds}}{N}, \quad \text{MaximumSpeed} = \max(\text{CurrentSpeed}, \text{MaximumSpeed})$$
4. **Trip Finalization:** If a vehicle remains stationary ($0\text{ km/h}$) for more than 5 minutes or ignition turns off, the trip is marked `Completed` and archived for interactive route playback.

---

# Page 5: Implementation, Quality Assurance & Verification

## 5.1 Verification Test Suite & Quality Results
The solution includes automated Unit and Integration test projects:
- **`FleetVision.UnitTests`**: Mathematical accuracy of Haversine distance, Ray-Casting algorithm containment, heading angle calculations, and Identity models.
- **`FleetVision.IntegrationTests`**: Full ASP.NET Core `WebApplicationFactory` TestServer testing of endpoints, cookie authentication, REST controllers, and device key security checks.

### Automated Test Execution Log:
```bash
dotnet test FleetVision.sln --logger:"console;verbosity=normal"
```

```
Passed!  - Failed: 0, Passed: 12, Skipped: 0, Total: 12, Duration: 914 ms - FleetVision.UnitTests.dll (net8.0)
Passed!  - Failed: 0, Passed: 10, Skipped: 0, Total: 10, Duration: 3.0 s - FleetVision.IntegrationTests.dll (net8.0)
========================================================================================================
Test Summary: 22 Passed | 0 Failed | 0 Skipped | Pass Rate: 100% | Total Duration: ~3.9 seconds
```

### Breakdown of Verified Test Specifications:
1. `HaversineDistance_KnownCoordinates_ReturnsAccurateDistance`: Verified accuracy within $\pm 0.5\%$ error margin against real highway distances.
2. `PolygonGeofence_PointInside_ReturnsTrue`: Verified Ray-Casting correctly flags interior points.
3. `PolygonGeofence_PointOutside_ReturnsFalse`: Verified exterior points correctly rejected.
4. `CalculateHeading_NorthEastMovement_ReturnsCorrectBearing`: Verified bearing calculation produces $45^{\circ}$ heading for equal northeast coordinate deltas.
5. `ApiTelemetryIngest_WithoutApiKey_ReturnsUnauthorized`: Confirms security rejects device payloads lacking `X-API-KEY`.
6. `ApiTelemetryIngest_ValidKey_ReturnsSuccess`: Confirms authorized hardware ingestion succeeds.
7. `ApiVehicles_ReturnsSuccessStatusCodeAndData`: Validates vehicle REST feed serialization.
8. `ApiSimulatorStatus_ReturnsSuccessStatusCode`: Validates live telemetry background service status.

## 5.2 UI/UX Engineering Highlights
- **Interactive 3D BMW M6 Canvas Visualizer**: Located on auth and landing pages ([`car3d-player.js`](file:///Users/namansharma/Desktop/402CA3/src/FleetVision.Web/wwwroot/js/car3d-player.js)), rendering 300 sequential HD video frames on an HTML5 `<canvas>` at 60 FPS with pointer drag physics and 360-degree rotation.
- **High-Contrast Dual-Theme Engine**: Built-in support for Enterprise Dark Mode (`data-theme="dark"` / `data-bs-theme="dark"`) and Clean Light Mode with persistent `localStorage` preference and synchronized map tile brightness.
- **Smooth Coordinate Interpolation**: Client-side Leaflet markers use browser `requestAnimationFrame` loops to interpolate between coordinates over the 1-second transmission window, producing fluid movement without abrupt jumps.

## 5.3 Hardware Integration & Device Onboarding
Physical telematics units (e.g., Teltonika FMB920, Queclink GL300) or mobile tracker apps stream to FleetVision without gateway transformations:

```http
POST /api/telemetry/ingest HTTP/1.1
Host: your-fleetvision-domain.com
Content-Type: application/json
X-API-KEY: FV-DEVICE-KEY-DEMO-2026

{
  "vehicleNumber": "PB10AB1234",
  "latitude": 30.901000,
  "longitude": 75.857300,
  "speed": 64.5,
  "heading": 145.2,
  "altitude": 240.0,
  "accuracy": 3.0,
  "ignitionOn": true,
  "fuelLevel": 85.0,
  "recordedAt": "2026-11-23T21:20:00Z",
  "source": "PhysicalGPSDevice"
}
```

## 5.4 Conclusion & Future Roadmap
FleetVision fulfills all enterprise requirements for modern real-time vehicle telematics tracking. By decoupling domain logic from persistence, integrating an authentic server-driven simulator along real road corridors, and enforcing high-precision spatial math, the platform provides an immediate, hardware-free demonstration experience while remaining fully prepared for industrial IoT deployment.

### Recommended Future Enhancements:
1. **Predictive Maintenance with ML.NET:** Supervised regression modeling predicting brake pad and oil degradation based on aggressive acceleration telemetry.
2. **OBD-II CAN-Bus Telematics:** Ingestion of DTC (Diagnostic Trouble Codes), engine temperature, and tire pressure metrics.
3. **Automated Multi-Vehicle Dispatch Optimization:** Integration of genetic algorithms or Dijkstra-based multi-depot vehicle routing (VRP) to optimize daily delivery routes.
