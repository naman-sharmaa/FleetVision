# FleetVision – Real-Time Vehicle Tracking & Fleet Intelligence System

[![Build Status](https://img.shields.io/badge/Build-Passing-brightgreen.svg)]()
[![Tests](https://img.shields.io/badge/Tests-22%20Passed%20(100%25)-success.svg)]()
[![Target Framework](https://img.shields.io/badge/Framework-.NET%208.0%20LTS-blue.svg)]()
[![Real-Time](https://img.shields.io/badge/Real--Time-SignalR%20WebSockets-purple.svg)]()
[![Maps](https://img.shields.io/badge/Maps-Leaflet%20%2B%20OpenStreetMap-orange.svg)]()

> **FleetVision** is an enterprise-grade, production-ready Full-Stack ASP.NET Core platform for live vehicle telemetry monitoring, intelligent geofencing, journey playback, and fleet analytics. Built with a realistic **Backend-Driven Live GPS Simulator** along authentic road networks, the platform operates seamlessly out-of-the-box without requiring physical GPS hardware, while supporting industrial telematics hardware ingestion.

---

## 🌟 Key System Capabilities

- 🛰️ **Live GPS Telemetry Ingestion:** Sub-second GPS processing engine handling speed, heading, altitude, ignition, and fuel metrics.
- 🗺️ **High-Performance Leaflet.js Map:** Real-time marker rotation via CSS transforms, `requestAnimationFrame` coordinate interpolation, status badges, and interactive vehicle drawers.
- 🛣️ **Server-Driven GPS Road Simulator:** Authentic OpenStreetMap (OSRM) highway traversal, heading calculation via $\text{atan2}$, speed variations, and 1x/2x/5x/10x simulation acceleration.
- ⭕ **Intelligent Geofencing:** Mathematical Point-in-Circle (Haversine) and Point-in-Polygon (Ray-Casting) detection triggering instant entry/exit events.
- 🚨 **Smart Alerts Engine:** Automated detection of overspeeding, geofence breaches, prolonged idling, and SOS panic alarms with real-time audio/visual notifications.
- ⏪ **Interactive Trip Playback:** Scrub through historical journeys with variable speed controls (0.5x to 5x), route breadcrumbs, and live telemetry HUD.
- 📊 **Executive Analytics & Reporting:** Interactive Chart.js visualisations for fleet health, speed distribution, distance trends, driver performance, and one-click CSV export.
- 🚘 **Interactive 3D BMW M6 Visualizer:** 300-frame HD 3D vehicle sequence rendered at 60 FPS on HTML5 `<canvas>` with 360-degree pointer drag physics.
- 🛡️ **Role-Based Security:** ASP.NET Core Identity authentication with distinct workflows for Fleet Managers (`Admin`) and Fleet Drivers (`Driver`).
- 🌗 **Adaptive Dual Themes:** Dark and Light mode styling with persistent local storage preferences.

---

## 🏗️ Architecture & Technology Stack

```mermaid
graph TD
    UI[Browser Clients<br>Leaflet.js / SignalR / 3D Canvas] -->|HTTP & WebSockets| Web[FleetVision.Web<br>MVC Controllers & REST API]
    Web -->|Invokes| App[FleetVision.Application<br>Telemetry Engine, Simulator, Services]
    App -->|Implements & Consumes| Core[FleetVision.Core<br>Entities, Enums, DTOs, Interfaces]
    Web -->|Consumes| Core
    Infra[FleetVision.Infrastructure<br>EF Core, SQL Server / SQLite, Seeder] -->|Implements| Core
    App -->|Queries via Interface| Infra
```

### Backend
- **Language & Runtime:** C# | .NET 8 LTS (with MSBuild RollForward compatibility)
- **Framework:** ASP.NET Core MVC & ASP.NET Core Web API
- **ORM & Database:** Entity Framework Core 8 (Microsoft SQL Server with automatic SQLite fallback)
- **Real-Time Engine:** ASP.NET Core SignalR (WebSockets, Server-Sent Events, Long Polling)
- **Security:** ASP.NET Core Identity (PBKDF2 Password Hashing, Anti-CSRF, Device API Key)
- **Background Engine:** `BackgroundService` / `IHostedService` for GPS simulation ticks
- **Logging:** Serilog structured file & console logging

### Frontend
- **Templating:** Razor Views (.cshtml) with HTML5 & CSS3
- **CSS Framework:** Bootstrap 5 & Bootstrap Icons
- **Mapping:** Leaflet.js 1.9.4 & OpenStreetMap
- **Charting:** Chart.js 4.4.1
- **Alert Dialogs:** SweetAlert2
- **3D Asset Engine:** HTML5 Canvas sequence player (300 HD frames of 3D BMW M6)

---

## 🚀 Quick Start Guide

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or .NET 9 / 10 SDK with major roll-forward enabled).

### 1. Clone & Build
```bash
# Navigate to the project root
cd /Users/namansharma/Desktop/402CA3

# Restore dependencies
dotnet restore FleetVision.sln

# Build solution
dotnet build FleetVision.sln
```

### 2. Run Test Suite
```bash
# Execute all 22 Unit and Integration tests
dotnet test FleetVision.sln
```
*All 12 unit tests and 10 integration tests will pass.*

### 3. Run the Application
```bash
# Run web application
dotnet run --project src/FleetVision.Web
```

Open your browser and navigate to:
**`http://localhost:5201`** (or `https://localhost:7201`)

---

## 🔑 Demo User Credentials

The database is pre-seeded on first run with complete administrative, driver, vehicle, and route records:

| Role | Email | Password | Permissions & Features |
| :--- | :--- | :--- | :--- |
| **Fleet Administrator** | `admin@fleetvision.com` | `Admin@123456` | Complete access: Fleet tracking, Simulator console, Geofences, Alerts, CRUD, Analytics |
| **Fleet Driver 1** | `driver1@fleetvision.com` | `Driver@123456` | Assigned vehicle view (`PB10AB1234`), personal trip history, driver alerts |
| **Fleet Driver 2** | `driver2@fleetvision.com` | `Driver@123456` | Assigned vehicle view (`PB08CD5678`), personal trip history, driver alerts |

> **Tip:** The login screen (`/Account/Login`) features one-click quick-fill buttons to populate credentials instantly.

---

## 🎮 How to Demonstrate the Live GPS Simulator

1. Log in as **Fleet Administrator** (`admin@fleetvision.com`).
2. Navigate to **Simulator** in the top navigation bar (`/Simulator`).
3. Click **"Start All Vehicles"** (or use the toggle on individual vehicle cards).
4. Click **"5x"** or **"10x"** to accelerate the simulation for demonstration.
5. Navigate to **Dashboard** or **Live Tracking** (`/Tracking`):
   - Watch vehicles smoothly traverse authentic Indian highway routes (GT Road, Delhi Express, Mumbai Western Highway, Bangalore Electronic City).
   - Click any moving vehicle icon on the map to open the **Live Telemetry Drawer** displaying speed, heading, driver, and fuel gauge.
   - Observe automatic **Geofence Entry/Exit** notices and **Overspeeding Alerts** triggered live in the top-right notification center without page refreshes!

---

## 📡 Physical GPS Hardware Ingestion

FleetVision is production-ready for real GPS hardware (Teltonika, Queclink, Concox) and mobile telematics apps.

### Endpoint:
`POST /api/telemetry/ingest`

### Required Headers:
```http
X-API-KEY: FV-DEVICE-KEY-DEMO-2026
Content-Type: application/json
```

### Ingestion Payload:
```json
{
  "vehicleNumber": "PB10AB1234",
  "latitude": 30.9010,
  "longitude": 75.8573,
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

---

## 📁 Solution Structure

```
FleetVision/
├── FleetVision.sln
│
├── src/
│   ├── FleetVision.Core/                   # Entities, Enums, DTOs, Interfaces
│   ├── FleetVision.Application/            # Telemetry Service, Simulator Manager, SignalR Hubs
│   ├── FleetVision.Infrastructure/         # EF Core DbContext, Providers, Seed Data
│   └── FleetVision.Web/                    # MVC Controllers, Razor Views, 3D Canvas, Leaflet Map
│
├── tests/
│   ├── FleetVision.UnitTests/              # 12 Unit Tests (Math, Geofence, Distance, DTOs)
│   └── FleetVision.IntegrationTests/       # 10 Integration Tests (TestServer, Endpoints, Auth)
│
├── docs/
│   ├── API_DOCUMENTATION.md                # Comprehensive REST API specifications & payloads
│   ├── ARCHITECTURE.md                     # Clean Architecture diagrams & dataflow
│   ├── GPS_SIMULATOR_GUIDE.md              # Simulator guide & OSRM integration details
│   ├── DATABASE_SETUP.md                   # SQL Server & SQLite configuration guide
│   └── BUILD_PROGRESS.md                   # Full 6-phase engineering build checklist
│
├── Creating_3D_BMW_M6_video_.../           # 300 HD frames of 3D vehicle sequence
└── README.md
```

---

## 🧪 Automated Test Suite

Run all automated unit and integration tests:
```bash
dotnet test FleetVision.sln
```

### Test Coverage Highlights:
- **`AuthenticationAndEntityTests`:** Identity user creation, role assignment, entity relationship validations.
- **`GeofenceAndTripTests`:** Haversine circle boundary detection, Ray-Casting polygon boundary tests, trip distance accumulation, average speed calculations.
- **`TelemetryAndSimulationTests`:** Heading calculation using spherical trigonometry ($\text{atan2}$), OSRM waypoint interpolation, speed multiplier calculations.
- **`FleetVisionIntegrationTests`:** ASP.NET Core `TestServer` HTTP verification of Login, Vehicles API, Tracking API, Simulator Status, Alerts API, Trips API, and Device Key authentication checks.

---

## 📚 Complete Technical Documentation

- 📖 [REST API Documentation](file:///Users/namansharma/Desktop/402CA3/docs/API_DOCUMENTATION.md)
- 🏛️ [System Architecture & Dataflow](file:///Users/namansharma/Desktop/402CA3/docs/ARCHITECTURE.md)
- 🛰️ [Live GPS Simulator Guide](file:///Users/namansharma/Desktop/402CA3/docs/GPS_SIMULATOR_GUIDE.md)
- 🗄️ [Database Setup & Schema Guide](file:///Users/namansharma/Desktop/402CA3/docs/DATABASE_SETUP.md)
- 📋 [Build Progress Checklist](file:///Users/namansharma/Desktop/402CA3/docs/BUILD_PROGRESS.md)

---

## 📄 License
This project is developed as an enterprise solution for demonstration and production deployment. Built with Google Antigravity.
