# FleetVision Live GPS Telemetry Simulator Guide

## 1. Overview

FleetVision includes a high-fidelity **Backend-Driven Live GPS Telemetry Simulator**.

Rather than using fake, frontend-only JavaScript animations, FleetVision simulates vehicle movement on the **ASP.NET Core server** along authentic road networks using **OpenStreetMap (OSRM)** route data. The simulated telemetry feeds into the exact same processing pipeline, database persistence layer, and SignalR broadcast pipeline as physical GPS hardware.

---

## 2. Simulation Engine Architecture

```
┌────────────────────────────────────────────────────────────────────────┐
│                      GpsSimulationBackgroundService                    │
│                      (ASP.NET Core IHostedService)                     │
└────────────────────────────────────┬───────────────────────────────────┘
                                     │ Periodic Tick (1s interval)
                                     ▼
┌────────────────────────────────────────────────────────────────────────┐
│                          GpsSimulationManager                          │
│               - Holds active vehicle route progress                    │
│               - Calculates distance, speed & bearing (Atan2)           │
│               - Applies multiplier & simulated traffic stops           │
└────────────────────────────────────┬───────────────────────────────────┘
                                     │ IngestTelemetryDto
                                     ▼
┌────────────────────────────────────────────────────────────────────────┐
│                       ITelemetryProcessingService                      │
│               - Database write (VehicleLocation, Trip)                 │
│               - Geofence detection (Haversine & Ray-Casting)           │
│               - Speed limit checks & alert generation                  │
│               - SignalR broadcast: ReceiveTelemetry & ReceiveAlert     │
└────────────────────────────────────────────────────────────────────────┘
```

### Key Technical Characteristics:
- **True Road Geometry:** Vehicles travel along real highway and urban street paths (e.g., Ludhiana GT Road, Delhi Ring Road, Mumbai Western Express Highway, Bangalore Electronic City Flyover).
- **Heading Calculation:** Vehicle orientation is computed dynamically using spherical trigonometry:
  $$\theta = \text{atan2}\left(\sin(\Delta lon) \cdot \cos(lat_2),\, \cos(lat_1) \cdot \sin(lat_2) - \sin(lat_1) \cdot \cos(lat_2) \cdot \cos(\Delta lon)\right)$$
- **Traffic Realism:** Vehicles vary their speed realistically, decelerate near intersection turn vertices, and occasionally idle at signals.
- **Speed Multipliers:** Supports 1x (real-time), 2x, 5x, and 10x simulation speeds for rapid demonstration of multi-hour cross-country journeys in minutes.

---

## 3. Controlling the Simulator via Web UI

Navigate to the **Simulator Control Center** in the web navigation bar (`/Simulator`):

### UI Controls:
1. **Global Start / Pause / Stop:**
   - **Start All:** Resumes movement for all enabled vehicles across active routes.
   - **Pause All:** Freezes telemetry stream without resetting vehicle positions.
   - **Reset / Stop:** Stops all movement and returns vehicles to their initial depot waypoints.
2. **Speed Multiplier Selector:**
   - Click **1x, 2x, 5x, or 10x** pill buttons to instantly accelerate vehicle traversal.
3. **Individual Vehicle Toggles:**
   - Each vehicle card features a toggle switch to enable or disable simulation for that specific vehicle independently.
4. **Live Progress Bars:**
   - Displays real-time route completion percentage, current road speed, and active route name.

---

## 4. Controlling the Simulator via REST API

The simulation engine can also be automated or integrated into testing pipelines using REST API calls:

### Start Simulation:
```bash
curl -X POST "http://localhost:5201/api/simulator/start" \
  -H "Content-Type: application/json" \
  -d '{"speedMultiplier": 5}'
```

### Pause Simulation:
```bash
curl -X POST "http://localhost:5201/api/simulator/pause"
```

### Set Speed Multiplier:
```bash
curl -X POST "http://localhost:5201/api/simulator/speed" \
  -H "Content-Type: application/json" \
  -d '{"speedMultiplier": 10}'
```

### Check Simulator Status:
```bash
curl -X GET "http://localhost:5201/api/simulator/status"
```

---

## 5. Pre-Seeded Real Routes

FleetVision comes pre-configured with 5 authentic Indian highway and metro routes:

| Route ID | Route Name | Origin -> Destination | Distance |
| :--- | :--- | :--- | :--- |
| **1** | **Ludhiana GT Road to Ambala** | Ludhiana (30.9010, 75.8573) -> Ambala (30.3782, 76.7767) | ~95 km |
| **2** | **Delhi Ring Road & Express** | Connaught Place (28.6315, 77.2167) -> Noida Sector 62 | ~22 km |
| **3** | **Mumbai Western Express Corridor**| Bandra (19.0596, 72.8295) -> Borivali (19.2288, 72.8541) | ~25 km |
| **4** | **Bengaluru Electronic City Flyover**| Koramangala (12.9352, 77.6245) -> Hosur Border | ~28 km |
| **5** | **Chandigarh Industrial Transit** | Chandigarh Sector 17 (30.7415, 76.7681) -> Mohali | ~14 km |

---

## 6. Connecting Physical GPS Hardware

When physical GPS trackers (e.g., Teltonika, Queclink, Concox) or custom mobile apps are ready for deployment, no architectural changes are required.

Simply configure the GPS device or gateway to send HTTP POST telemetry packets to:

```http
POST /api/telemetry/ingest HTTP/1.1
Host: your-fleetvision-domain.com
X-API-KEY: FV-DEVICE-KEY-DEMO-2026
Content-Type: application/json

{
  "vehicleNumber": "PB10AB1234",
  "latitude": 30.901000,
  "longitude": 75.857300,
  "speed": 62.4,
  "heading": 138.5,
  "altitude": 248.0,
  "accuracy": 2.5,
  "ignitionOn": true,
  "fuelLevel": 82.0,
  "recordedAt": "2026-11-23T21:15:00Z",
  "source": "PhysicalGPSDevice"
}
```

The system will ingest the hardware telemetry, trigger geofence boundaries, record trip logs, and broadcast updates to operators in real time.
