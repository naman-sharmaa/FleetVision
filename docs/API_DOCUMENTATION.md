# FleetVision REST API Documentation

FleetVision provides a RESTful API and SignalR WebSockets interface for fleet tracking, vehicle telemetry ingestion, simulation control, geofence monitoring, and trip analysis.

---

## 1. Authentication & Security

FleetVision supports two authentication schemes:

1. **Session & Cookie Authentication:** Used by the administrative and driver web portal (ASP.NET Core Identity cookies).
2. **Device API Key Authentication:** Used by physical GPS IoT trackers, in-vehicle telematics units, and simulation engines for ingestion.

### Device Ingestion Header:
```http
X-API-KEY: FV-DEVICE-KEY-DEMO-2026
Content-Type: application/json
```
*(Configured via `FleetVisionSettings:DeviceApiKey` in `appsettings.json`)*.

---

## 2. Telemetry Ingestion API (GPS Devices / Telematics)

### Ingest Telemetry Data
Ingests a single GPS telemetry packet from an onboard telematics unit, mobile device, or simulator. Telemetry is automatically matched to a registered vehicle, saved to historical records, checked against geofences, monitored for speeding, and broadcast via SignalR in real time.

- **Endpoint:** `POST /api/telemetry/ingest`
- **Headers:**
  - `X-API-KEY: FV-DEVICE-KEY-DEMO-2026`
  - `Content-Type: application/json`

#### Request Payload:
```json
{
  "vehicleNumber": "PB10AB1234",
  "latitude": 30.9010,
  "longitude": 75.8573,
  "speed": 65.5,
  "heading": 175.2,
  "altitude": 240.5,
  "accuracy": 3.2,
  "ignitionOn": true,
  "fuelLevel": 78.5,
  "recordedAt": "2026-11-23T21:00:00Z",
  "source": "Device"
}
```

#### Response (200 OK):
```json
{
  "success": true,
  "telemetry": {
    "vehicleId": 1,
    "vehicleNumber": "PB10AB1234",
    "vehicleName": "Freightliner Express 01",
    "latitude": 30.9010,
    "longitude": 75.8573,
    "speed": 65.5,
    "heading": 175.2,
    "status": "Moving",
    "healthStatus": "Good",
    "fuelLevel": 78.5,
    "ignitionOn": true,
    "recordedAt": "2026-11-23T21:00:00Z"
  }
}
```

#### Curl Example:
```bash
curl -X POST "http://localhost:5201/api/telemetry/ingest" \
  -H "Content-Type: application/json" \
  -H "X-API-KEY: FV-DEVICE-KEY-DEMO-2026" \
  -d '{
    "vehicleNumber": "PB10AB1234",
    "latitude": 30.9010,
    "longitude": 75.8573,
    "speed": 65.5,
    "heading": 175.2,
    "ignitionOn": true
  }'
```

---

## 3. Real-Time Tracking APIs

### Get All Vehicles Live Locations
Returns the latest known GPS location, speed, heading, and status for all active fleet vehicles.

- **Endpoint:** `GET /api/tracking/live`
- **Response (200 OK):**
```json
[
  {
    "vehicleId": 1,
    "vehicleNumber": "PB10AB1234",
    "vehicleName": "Freightliner Express 01",
    "latitude": 30.901000,
    "longitude": 75.857300,
    "speed": 55.4,
    "heading": 142.0,
    "status": "Moving",
    "healthStatus": "Good",
    "fuelLevel": 85.0,
    "ignitionOn": true,
    "recordedAt": "2026-11-23T21:10:00Z",
    "driverName": "Rajesh Kumar"
  }
]
```

### Get Single Vehicle Location
Returns the latest location packet for a specific vehicle by ID.

- **Endpoint:** `GET /api/tracking/vehicle/{id}`
- **Response (200 OK):**
```json
{
  "vehicleId": 1,
  "vehicleNumber": "PB10AB1234",
  "vehicleName": "Freightliner Express 01",
  "latitude": 30.901000,
  "longitude": 75.857300,
  "speed": 55.4,
  "heading": 142.0,
  "status": "Moving",
  "healthStatus": "Good",
  "fuelLevel": 85.0,
  "ignitionOn": true,
  "recordedAt": "2026-11-23T21:10:00Z"
}
```

---

## 4. Vehicle Management APIs

### List All Vehicles
Returns all vehicles in the fleet with active status and assigned driver.

- **Endpoint:** `GET /api/vehicles`
- **Response (200 OK):**
```json
[
  {
    "id": 1,
    "vehicleNumber": "PB10AB1234",
    "vehicleName": "Freightliner Express 01",
    "vehicleType": "HeavyDutyTruck",
    "model": "Cascadia 2024",
    "manufacturer": "Freightliner",
    "registrationNumber": "IND-PB-10-AB-1234",
    "fuelType": "Diesel",
    "fuelCapacity": 300.0,
    "currentFuelLevel": 85.0,
    "maximumSpeed": 90.0,
    "status": "Moving",
    "healthStatus": "Good",
    "lastLatitude": 30.901000,
    "lastLongitude": 75.857300,
    "lastKnownSpeed": 55.4,
    "lastHeading": 142.0,
    "lastTelemetryAt": "2026-11-23T21:10:00Z",
    "assignedDriverName": "Rajesh Kumar"
  }
]
```

### Get Vehicle by ID
- **Endpoint:** `GET /api/vehicles/{id}`
- **Response (200 OK):** Full vehicle record with telemetry metadata.

### Create Vehicle
- **Endpoint:** `POST /api/vehicles`
- **Payload:**
```json
{
  "vehicleNumber": "DL01XY9999",
  "vehicleName": "Delivery Van Alpha",
  "vehicleType": "DeliveryVan",
  "model": "Transit 350",
  "manufacturer": "Ford",
  "registrationNumber": "IND-DL-01-XY-9999",
  "fuelType": "Diesel",
  "fuelCapacity": 80.0,
  "maximumSpeed": 80.0
}
```

### Update Vehicle
- **Endpoint:** `PUT /api/vehicles/{id}`

### Delete Vehicle (Soft Delete)
- **Endpoint:** `DELETE /api/vehicles/{id}`
- **Response (200 OK):** `{ "success": true, "message": "Vehicle deactivated successfully." }`

---

## 5. Live GPS Simulator APIs

FleetVision contains an OpenStreetMap-driven GPS movement simulator. These endpoints allow administrators to inspect simulator status, start/pause/stop movement, adjust real-time multipliers, and toggle individual vehicles.

### Get Simulator Status
- **Endpoint:** `GET /api/simulator/status`
- **Response (200 OK):**
```json
{
  "isRunning": true,
  "speedMultiplier": 2,
  "totalSimulatedVehicles": 10,
  "activeVehicleCount": 8,
  "vehicles": [
    {
      "vehicleId": 1,
      "vehicleNumber": "PB10AB1234",
      "vehicleName": "Freightliner Express 01",
      "isRunning": true,
      "currentLatitude": 30.901000,
      "currentLongitude": 75.857300,
      "currentSpeed": 55.4,
      "heading": 142.0,
      "progressPercentage": 43.5,
      "routeName": "Ludhiana GT Road to Ambala"
    }
  ]
}
```

### Start Simulator
- **Endpoint:** `POST /api/simulator/start`
- **Payload (Optional):**
```json
{
  "speedMultiplier": 5
}
```

### Pause Simulator
- **Endpoint:** `POST /api/simulator/pause`

### Stop Simulator
- **Endpoint:** `POST /api/simulator/stop`

### Set Speed Multiplier
- **Endpoint:** `POST /api/simulator/speed`
- **Payload:**
```json
{
  "speedMultiplier": 5
}
```
*(Accepts values: 1, 2, 5, 10)*.

### Toggle Specific Vehicle
- **Endpoint:** `POST /api/simulator/vehicle/{vehicleId}/toggle`
- **Response (200 OK):** `{ "success": true, "isRunning": false }`

---

## 6. Geofences APIs

### List Geofences
- **Endpoint:** `GET /api/geofences`
- **Response (200 OK):**
```json
[
  {
    "id": 1,
    "name": "Ludhiana Logistics Hub",
    "description": "Primary northern distribution center",
    "shapeType": "Circle",
    "centerLatitude": 30.901000,
    "centerLongitude": 75.857300,
    "radius": 1500.0,
    "isActive": true
  },
  {
    "id": 4,
    "name": "Delhi NCR Restricted Outer Ring",
    "description": "Commercial vehicle restricted zone during peak hours",
    "shapeType": "Polygon",
    "polygonCoordinates": "[[28.7500,77.0500],[28.7500,77.3000],[28.5500,77.3000],[28.5500,77.0500]]",
    "isActive": true
  }
]
```

### Create Geofence
- **Endpoint:** `POST /api/geofences`
- **Payload (Circular):**
```json
{
  "name": "Chandigarh Depot",
  "description": "Regional transit yard",
  "shapeType": "Circle",
  "centerLatitude": 30.7333,
  "centerLongitude": 76.7794,
  "radius": 800.0,
  "isActive": true
}
```

---

## 7. Alerts & Incidents APIs

### List Alerts
- **Endpoint:** `GET /api/alerts?acknowledged=false`
- **Response (200 OK):**
```json
[
  {
    "id": 1,
    "vehicleId": 3,
    "vehicleNumber": "HR26EF9012",
    "vehicleName": "Eicher Pro 3015",
    "alertType": "Speeding",
    "severity": "Warning",
    "title": "Speed Limit Exceeded (86 km/h)",
    "description": "Vehicle exceeded the 80 km/h speed threshold on NH-44.",
    "latitude": 28.6250,
    "longitude": 77.2090,
    "createdAt": "2026-11-23T20:30:00Z",
    "isAcknowledged": false
  }
]
```

### Acknowledge Alert
- **Endpoint:** `POST /api/alerts/{id}/ack`
- **Response (200 OK):**
```json
{
  "success": true,
  "message": "Alert acknowledged successfully."
}
```

### Trigger SOS / Panic Alarm (Demo Trigger)
- **Endpoint:** `POST /api/alerts/trigger-sos`
- **Payload:**
```json
{
  "vehicleId": 1,
  "description": "Driver panic button triggered via mobile app"
}
```

---

## 8. Trips & Route History APIs

### List Historical Trips
- **Endpoint:** `GET /api/trips?vehicleId=1`
- **Response (200 OK):**
```json
[
  {
    "id": 1,
    "vehicleId": 1,
    "vehicleNumber": "PB10AB1234",
    "driverName": "Rajesh Kumar",
    "startedAt": "2026-11-23T14:00:00Z",
    "endedAt": "2026-11-23T17:30:00Z",
    "totalDistance": 142.5,
    "averageSpeed": 62.0,
    "maximumSpeed": 88.0,
    "fuelConsumed": 28.5,
    "tripStatus": "Completed"
  }
]
```

### Get Trip Details with Breadcrumbs (Playback)
- **Endpoint:** `GET /api/trips/{id}`
- **Response (200 OK):**
```json
{
  "trip": {
    "id": 1,
    "vehicleNumber": "PB10AB1234",
    "driverName": "Rajesh Kumar",
    "totalDistance": 142.5,
    "averageSpeed": 62.0,
    "maximumSpeed": 88.0,
    "tripStatus": "Completed"
  },
  "breadcrumbs": [
    {
      "latitude": 30.901000,
      "longitude": 75.857300,
      "speed": 0.0,
      "heading": 0.0,
      "recordedAt": "2026-11-23T14:00:00Z"
    },
    {
      "latitude": 30.850000,
      "longitude": 75.920000,
      "speed": 64.0,
      "heading": 135.0,
      "recordedAt": "2026-11-23T14:05:00Z"
    }
  ]
}
```

---

## 9. Real-Time SignalR WebSockets Hub

- **Hub URL:** `/hubs/vehicleTracking`
- **Transport Protocols:** WebSockets, Server-Sent Events, Long Polling.

### Client-Side JavaScript Setup:
```javascript
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/vehicleTracking")
    .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
    .build();

// Telemetry streaming event
connection.on("ReceiveTelemetry", (data) => {
    console.log("Telemetry received:", data.vehicleNumber, data.latitude, data.longitude, data.speed);
});

// Real-time alert notifications
connection.on("ReceiveAlert", (alert) => {
    console.warn("ALERT:", alert.severity, alert.title);
});

// Simulator state changes
connection.on("SimulationStateChanged", (state) => {
    console.log("Simulation state changed:", state.isRunning, state.speedMultiplier);
});

await connection.start();
```
