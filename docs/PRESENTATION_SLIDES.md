# FleetVision: Real-Time Vehicle Tracking System
## Academic & Project Presentation Deck (10 Slides)

**Course:** INT402 – Capstone Project / Full-Stack Web Development  
**Institution:** School of Computer Science & Engineering, Lovely Professional University (LPU)  
**Author:** Naman Sharma  
**Repository:** [https://github.com/naman-sharmaa/FleetVision](https://github.com/naman-sharmaa/FleetVision)  
**Presentation File:** [FleetVision_Presentation.pptx](file:///Users/namansharma/Desktop/402CA3/docs/FleetVision_Presentation.pptx)

---

## Slide Index & Overview

| Slide # | Slide Title | Key Objective / Focus Area |
| :---: | :--- | :--- |
| **01** | Title & Project Introduction | Project identity, student details, technology banner, core thesis |
| **02** | Problem Statement & Industry Motivation | Inefficiencies in logistics, lack of real-time visibility, telemetry hardware dependency |
| **03** | Proposed Solution & Core Innovation | Unified fleet platform, realistic road simulation, WebSocket telemetry push |
| **04** | System Architecture & Technology Stack | 4-Tier Clean Architecture, ASP.NET Core 8 LTS, EF Core, SignalR, Leaflet.js |
| **05** | Live GPS Simulator & Telemetry Engine | Math behind movement ($\text{atan2}$ heading calculation, Haversine interpolation), background worker |
| **06** | Intelligent Geofencing & Alert Rules | Circular (Haversine) & Polygon (Ray-Casting algorithm) spatial boundary triggers |
| **07** | Automated Trips & Historical Route Replay | State machines (Idle $\to$ InTransit $\to$ Completed), step-by-step breadcrumb playback |
| **08** | Fleet Management, Health & 3D Visualizer | Driver-vehicle assignment, maintenance scheduling, HTML5 Canvas 3D model render |
| **09** | Executive Analytics & Quality Assurance | Speed distributions, fuel analytics, Chart.js, 22/22 Automated Tests |
| **10** | Conclusion, Future Roadmap & Q&A | Summary of deliverables, edge IoT hardware integration, defense Q&A |

---

## Detailed Slide-by-Slide Content & Speaker Notes

### Slide 1: Title & Project Introduction
- **Header:** FleetVision – Real-Time Vehicle Tracking System
- **Subtitle:** Production-Grade Enterprise Fleet Telemetry & Management Platform
- **Key Details:**
  - **Student Name:** Naman Sharma
  - **Program:** B.Tech Computer Science and Engineering
  - **Department:** School of Computer Science & Engineering, Lovely Professional University (LPU)
  - **Technology Stack:** ASP.NET Core 8.0 LTS • SignalR • EF Core • Leaflet.js • OpenStreetMap • MS SQL Server
- **Speaker Notes:**
  > *"Good morning, respected professors and evaluation panel. Today, I am proud to present FleetVision, an enterprise-grade real-time vehicle tracking and fleet management ecosystem built on .NET 8.0 LTS. The project provides millisecond-level live map updates, dynamic geofencing, automated trip lifecycle management, and a realistic road-geometry GPS simulation engine."*

---

### Slide 2: Problem Statement & Industry Motivation
- **Header:** Problem Statement & Industry Challenges
- **Key Cards:**
  1. **Lack of Real-Time Visibility:** Fleet managers suffer from static periodic updates, blind spots, and delayed emergency response during transit.
  2. **High Telemetry Hardware Barrier:** Development and academic testing of tracking software are conventionally blocked by costly physical GPS trackers and cellular SIM plans.
  3. **Data Fragmentation:** Maintenance schedules, driver assignments, fuel consumption, and alert logs are siloed across disconnected spreadsheets and software.
- **Speaker Notes:**
  > *"Modern logistics and supply chains lose billions annually due to fuel pilferage, unauthorized route diversions, and unmonitored driver behavior. Furthermore, building software for GPS tracking usually requires expensive physical devices. FleetVision solves both operational logistics hurdles and telemetry simulation challenges in one unified system."*

---

### Slide 3: Proposed Solution & Core Innovation
- **Header:** Proposed Solution & Core Innovation
- **Key Cards:**
  1. **Zero-Latency Live Tracking:** Bi-directional SignalR WebSocket telemetry broadcasting vehicle positions to interactive Leaflet.js/OSM maps without browser polling.
  2. **Realistic Road-Route Simulation:** Server-side `BackgroundService` streaming coordinate-accurate vehicle physics along real-world highway coordinates.
  3. **Unified Fleet Management:** End-to-end platform covering RBAC authentication, trip lifecycle recording, geofence violations, and preventive maintenance.
- **Speaker Notes:**
  > *"FleetVision provides a single pane of glass. Rather than having a frontend script move dummy pins, our backend runs an IHostedService that feeds genuine telemetry through the identical pipeline used by production IoT devices. Whether data originates from physical OBDI/GPS hardware or our background simulator, the business logic treats it with equal fidelity."*

---

### Slide 4: System Architecture & Technology Stack
- **Header:** System Architecture & Clean Design
- **Architecture Highlights:**
  - **Clean 4-Tier Separation:**
    - `FleetVision.Core`: Domain entities, Enums, DTOs, and Business Interfaces.
    - `FleetVision.Application`: Telemetry processing, Geofencing, Alert dispatching, and Background Simulators.
    - `FleetVision.Infrastructure`: EF Core, SQL Server configurations, Repository implementations, and Identity.
    - `FleetVision.Web`: Thin ASP.NET MVC controllers, SignalR Hubs, Razor views, and RESTful API endpoints.
  - **Security & Authorization:** ASP.NET Core Identity with PBKDF2 password hashing, Anti-forgery CSRF tokens, and Role-Based Access Control (Admin vs. Driver).
- **Speaker Notes:**
  > *"We implemented a Clean Architecture pattern where business rules remain completely decoupled from database mechanics and presentation layers. Controllers are deliberately thin, delegating all operations to application services. Dependency Injection guarantees high testability and modularity."*

---

### Slide 5: Live GPS Simulator & Telemetry Engine
- **Header:** Live GPS Simulator & Telemetry Engine
- **Core Algorithms & Execution:**
  - **Background Worker (`IHostedService`):** High-frequency asynchronous timer emitting 2-second telemetry packets (Latitude, Longitude, Speed, Heading, Fuel Level).
  - **Spherical Heading Calculation:**
    $$\theta = \text{atan2}\left(\sin(\Delta\lambda)\cdot\cos(\phi_2), \; \cos(\phi_1)\cdot\sin(\phi_2) - \sin(\phi_1)\cdot\cos(\phi_2)\cdot\cos(\Delta\lambda)\right)$$
    Allows vehicle map icons to rotate dynamically to reflect true compass bearing.
  - **Road Coordinate Interpolation:** Smooth interpolation between consecutive GPS waypoints to emulate acceleration and deceleration curves.
- **Speaker Notes:**
  > *"Our simulation engine calculates exact bearing angles using spherical trigonometry and atan2 math. As each coordinate advances along the road, the vehicle heading is updated in degrees, smoothly turning the car icon on the Leaflet map in real time."*

---

### Slide 6: Intelligent Geofencing & Alert Rules
- **Header:** Intelligent Geofencing & Automated Alert Rules
- **Geofence Models:**
  1. **Circular Geofencing:**
     - Computes great-circle distance between vehicle coordinate and center point via the **Haversine Formula**:
       $$d = 2R \cdot \arcsin\left(\sqrt{\sin^2\left(\frac{\Delta\phi}{2}\right) + \cos(\phi_1)\cos(\phi_2)\sin^2\left(\frac{\Delta\lambda}{2}\right)}\right)$$
  2. **Polygon Geofencing (Ray-Casting Algorithm):**
     - Emits a virtual horizontal semi-infinite ray from vehicle $(x, y)$. If it crosses an odd number of boundary edges, the vehicle is inside; if even, outside.
- **Instant Alerts:** Triggers instantaneous Over-Speeding, Geofence Entry/Exit, and Low Fuel alerts with visual badges and SweetAlert notifications.
- **Speaker Notes:**
  > *"FleetVision supports both circular radial zones and irregular polygon boundaries. We implemented the Jordan Curve Theorem Ray-Casting algorithm in C#. If a vehicle breaches an authorized perimeter, an alert is recorded in SQL Server and immediately broadcast to the dispatcher's dashboard."*

---

### Slide 7: Automated Trips & Historical Route Replay
- **Header:** Automated Trip Lifecycle & Route Playback
- **Features:**
  - **Automated Trip State Machine:** Transitions seamlessly across `Idle` $\to$ `InTransit` $\to$ `Completed` upon engine ignition and trip closure.
  - **Metric Accumulation:** Calculates total distance traveled, maximum speed attained, average trip velocity, and fuel consumption.
  - **Interactive Route Playback:** Dispatches sorted historical breadcrumb coordinates to Leaflet.js with interactive play, pause, progress slider, and variable speed multipliers ($1\times, 2\times, 5\times$).
- **Speaker Notes:**
  > *"Every journey is tracked as an atomic trip record. Our trip replay engine allows dispatchers to select any past trip and visually replay the exact route with color-coded speed segments, pinpointing where excessive speeding or detours occurred."*

---

### Slide 8: Fleet Operations, Preventive Maintenance & 3D Visualizer
- **Header:** Fleet Management, Maintenance & 3D Visualizer
- **Key Capabilities:**
  1. **Driver & Vehicle Assignment:** Full CRUD operations linking licensed drivers to specific vehicle telemetry IDs.
  2. **Preventive Maintenance Tracker:** Service intervals, odometer thresholds, maintenance logs, and cost auditing.
  3. **Interactive 3D BMW M6 Visualizer:** Pure HTML5 Canvas 3D wireframe vehicle visualizer with interactive 360-degree mouse drag rotation and speed-reactive wireframe pulses.
- **Speaker Notes:**
  > *"Beyond 2D tracking, FleetVision includes an interactive 3D vehicle canvas renderer that rotates smoothly in response to user drag and telemetry velocity, providing an engaging UI experience without heavy WebGL dependencies."*

---

### Slide 9: Executive Analytics & Quality Assurance
- **Header:** Executive Analytics & Rigorous Testing
- **Key Metrics & Test Coverage:**
  - **Interactive Chart.js Dashboards:** Vehicle status distributions (Active, Idle, Inactive), fleet fuel efficiency curves, monthly trip distance bar charts, and alert severity breakdowns.
  - **Automated Test Suite (22/22 Passing):**
    - `12 Unit Tests`: Haversine math, Ray-Casting point-in-polygon, heading calculations, and DTO validations.
    - `10 Integration Tests`: HTTP endpoint status codes, role authorization filters, and in-memory EF Core database queries.
- **Speaker Notes:**
  > *"Quality assurance is fundamental. We wrote 22 automated tests covering both unit logic and full integration test workflows, ensuring 100% of mathematical algorithms and core HTTP endpoints perform reliably without regressions."*

---

### Slide 10: Conclusion, Future Roadmap & Q&A
- **Header:** Conclusion, Future Scope & Defense Q&A
- **Summary of Achievements:**
  - Production-ready ASP.NET Core 8 LTS real-time fleet telemetry system.
  - Zero-lag SignalR WebSocket updates with Leaflet.js mapping.
  - High-contrast Dark Mode & WCAG 2.1 compliance.
  - Complete documentation, academic report, and 22/22 automated test verification.
- **Future Roadmap:**
  - Physical OBD-II hardware GPS integration via MQTT/TCP sockets.
  - AI-driven predictive maintenance and route optimization using machine learning.
  - Native iOS & Android cross-platform mobile apps using .NET MAUI.
- **Open for Questions:** *"Thank you! We welcome questions from the panel."*
- **Speaker Notes:**
  > *"In conclusion, FleetVision demonstrates how modern .NET architecture, real-time WebSockets, and spatial algorithms can transform fleet logistics into an automated, transparent, and scalable system. Thank you for your time, and I am now open to your questions."*

---

## Likely Viva / Defense Questions & Answers

1. **Q: Why did you choose ASP.NET Core SignalR over REST polling for vehicle tracking?**  
   *A:* REST polling creates massive HTTP overhead (headers, handshake, connection teardown) and induces latency. SignalR maintains persistent, lightweight WebSocket connections, allowing the server to push telemetry the instant it is generated with sub-50ms latency.

2. **Q: How does your polygon geofencing algorithm handle complex shapes?**  
   *A:* We use the Ray-Casting algorithm based on the Jordan Curve Theorem. We cast a horizontal ray from the vehicle's coordinate to infinity and count how many polygon edge segments it intersects. If the count is odd, the coordinate is strictly inside the polygon.

3. **Q: How does the simulation engine prevent fake client-side movement?**  
   *A:* The simulator is an ASP.NET Core `BackgroundService` hosted directly in the web server process. It calculates coordinates along genuine road routes, writes records to the database, checks geofences, and pushes updates through the exact same SignalR Hub that physical GPS hardware would use.
