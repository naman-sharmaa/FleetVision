# Annexure-I: Title Page

**Student Innovation Report**  
Submitted in partial fulfilment of the requirements for the award of degree of  
**B.Tech. (Computer Science and Engineering)**  

Submitted to:  
**LOVELY PROFESSIONAL UNIVERSITY, PHAGWARA, PUNJAB**  

**SUBMITTED BY:**  
- **Name of Student:** Palki / [Your Name]  
- **Registration Number:** 12313843 / [Your Registration Number]  
- **Signature of the Student:** ___________________________  

---

# Annexure-II: Student Declaration

**To Whom It May Concern**  

I, **Palki / [Your Name]**, Registration Number **[12313843 / Your Registration Number]**, hereby declare that the work done by me on **"FLEETVISION – REAL-TIME VEHICLE TRACKING AND FLEET INTELLIGENCE SYSTEM"** from October 2026 to November 2026, is an authentic record of original work completed towards the partial fulfilment of the requirements for the award of the degree of **B.Tech. in Computer Science and Engineering** at **Lovely Professional University, Phagwara, Punjab**.

**Student Name:** Palki  
**Registration Number:** 12313843  
**Dated:** 23/11/2026  

---

# Table of Contents

- **Annexure-I: Title Page**
- **Annexure-II: Student Declaration**
- **CHAPTER 1: INTRODUCTION OF THE PROJECT UNDERTAKEN**
  - 1.1 Introduction
  - 1.2 Objectives of the Work Undertaken
  - 1.3 Scope of the Work
  - 1.4 Importance and Applicability
  - 1.5 Relevance of the Project
  - 1.6 Implementation Methodology
- **CHAPTER 2: BRIEF DESCRIPTION OF THE WORK DONE**
  - 2.1 Position and Roles
  - 2.2 Activities and Equipment Handled
  - 2.3 Technical Challenges Faced and How They Were Tackled
  - 2.4 Learning Outcomes
  - 2.5 Data Architecture and Operational Metrics
- **CHAPTER 3: SYSTEM ARCHITECTURE, MODULES AND FUNCTIONALITY**
  - 3.1 Introduction
  - 3.2 Executive Fleet Command Dashboard (`/Dashboard`)
  - 3.3 Live Interactive GPS Tracking Radar (`/Tracking`)
  - 3.4 Backend Live GPS Telemetry Simulator (`/Simulator`)
  - 3.5 Geofence Management & Boundary Detection (`/Geofences`)
  - 3.6 Incident Alert Management & Emergency SOS Trigger (`/Alerts`)
  - 3.7 Historical Trip Logging & Interactive Playback Engine (`/Trips`)
  - 3.8 Vehicle Fleet Management & Telemetry History (`/Vehicles`)
  - 3.9 Driver Management & Asset Allocation (`/Drivers`)
  - 3.10 Fleet Maintenance Logs & Expense Management (`/Maintenance`)
  - 3.11 Fleet Intelligence, Analytics & Data Export (`/Analytics`)
  - 3.12 Authentication, Role-Based Access Control & 3D Interactive BMW M6 Visualizer (`/Account/Login`)
- **CHAPTER 4: CONCLUSION AND FUTURE PERSPECTIVE**
  - 4.1 Conclusion
  - 4.2 Key Observations
  - 4.3 Future Perspective
- **REFERENCES**

---

# CHAPTER 1: INTRODUCTION OF THE PROJECT UNDERTAKEN

## 1.1 Introduction
**FleetVision** is an enterprise-grade real-time vehicle tracking and fleet intelligence platform developed using **C# and ASP.NET Core MVC (.NET 8 LTS)**. Built to solve critical challenges faced by transportation companies, logistics operators, and commercial vehicle owners, the platform provides a centralized, automated digital workspace for fleet managers and drivers.

Managing moving vehicles manually is difficult, unsafe, and expensive. Traditional transport operations suffer from lack of live location visibility, unauthorized detours, dangerous speeding, unplanned vehicle breakdowns, and inefficient fuel usage. **FleetVision** resolves these challenges through an integrated suite of modules:
1. **Live GPS Tracking Radar:** Real-time vehicle monitoring on interactive OpenStreetMap and Leaflet maps with automatic bearing angle rotation and smooth coordinate animation.
2. **Backend Live GPS Telemetry Simulator:** A built-in simulation engine that moves vehicles along real highway and city routes using OpenStreetMap (OSRM) data, eliminating the need for expensive physical GPS devices for demonstration.
3. **Smart Geofencing System:** Circular and polygon safety boundaries that trigger instant alerts when a vehicle enters or exits a restricted or designated depot area.
4. **Intelligent Alert Engine:** Real-time notifications for overspeeding, geofence breaches, extended idle times, and driver SOS emergency signals.
5. **Historical Journey Replay:** Route playback tool allowing operators to review historical trips with speed controls, timeline sliders, and point-by-point telemetry readings.
6. **Fleet & Driver Management:** Complete records for commercial vehicles, driver licenses, maintenance logs, and fuel analytics.

## 1.2 Objectives of the Work Undertaken
The primary objective was to gain hands-on experience in full-stack web development using C#, ASP.NET Core, SignalR, Entity Framework Core, and modern JavaScript, and to understand how frontend mapping, backend services, and databases connect to create an industrial tracking system. Key objectives included:
- **Understanding Clean Architecture in ASP.NET Core:** Structuring the solution into Core, Application, Infrastructure, and Web presentation layers for modular, testable code.
- **Implementing Real-Time Communication with SignalR:** Using WebSockets to stream live coordinates from server to browser without requiring page refreshes.
- **Building a Realistic GPS Telemetry Simulator:** Creating a background service (`IHostedService`) that calculates vehicle movement, heading angles, and simulated traffic stops on actual roads.
- **Designing Mathematical Geofencing Algorithms:** Implementing the Haversine formula for circular zones and the Ray-Casting algorithm for polygonal geofences.
- **Developing an Automated Trip Lifecycle Engine:** Automatically detecting when a trip starts (speed > 5 km/h), tracking total distance and fuel burn, and completing the trip when parked.
- **Managing Fleet and Driver Operations:** Providing complete CRUD (Create, Read, Update, Delete) modules for vehicles, drivers, service records, and geofences.
- **Designing Responsive Interfaces with Dark & Light Themes:** Creating a modern UI with Bootstrap 5, high-contrast dark mode, and an interactive 360-degree 3D BMW M6 Canvas player.
- **Ensuring Software Reliability through Testing:** Writing unit and integration tests to verify database relationships, spatial math, and API security.

## 1.3 Scope of the Work
The scope covers all layers of modern full-stack software development:
- **Database Layer (Entity Framework Core + SQL Server / SQLite Fallback):** Designing relational schemas for vehicles, drivers, location history, trips, geofences, alerts, and maintenance records with composite indexing and decimal coordinate precision (`DECIMAL(18,6)`).
- **Backend Application Layer (C# + ASP.NET Core Web API & SignalR):** Developing RESTful APIs, telemetry validation pipelines, background simulation clocks, geofence state transitions, and SignalR WebSocket hubs.
- **Frontend Presentation Layer (Razor Views + Leaflet.js + Chart.js + Canvas):** Building interactive web screens, map marker animation loops with `requestAnimationFrame`, Chart.js analytic graphs, and responsive mobile-friendly layouts.
- **Simulation and Hardware Ingestion Layer:** Generating telemetry using real OpenStreetMap highway waypoints (GT Road, Delhi Express, Mumbai Western Highway), and accepting external hardware telemetry via authenticated REST endpoints (`X-API-KEY`).
- **Security & User Management Layer:** Managing user accounts using ASP.NET Core Identity with role-based policies for Administrators and Drivers, CSRF protection, and password hashing.

## 1.4 Importance and Applicability
- **Logistics & Supply Chain:** Eliminates blind spots by giving managers exact vehicle locations, estimated arrival times, and instant deviation alerts.
- **Driver Safety & Compliance:** Automatically records speeding violations and harsh driving, improving safety on public highways.
- **Fuel Economy & Maintenance:** Monitors fuel levels, idling losses, and maintenance schedules, significantly reducing operational expenses.
- **Academic & Industry Relevance:** Bridges the gap between classroom computer science concepts (spherical geometry, ray casting, design patterns) and real-world commercial software.

## 1.5 Relevance of the Project
Transportation is the backbone of global commerce. With rising fuel prices and growing urban traffic, intelligent fleet tracking has become mandatory. Many small businesses cannot afford expensive hardware setups during initial evaluation. FleetVision addresses this by pairing an enterprise tracking core with a realistic road-network simulator. This project provided invaluable practical exposure to full-stack .NET 8 development, asynchronous programming, spatial mathematics, and modern web application design.

## 1.6 Implementation Methodology
1. **Requirement Analysis & Architecture Setup:** Defined requirements, created the 4-layer Clean Architecture solution (`FleetVision.sln`), and configured .NET 8 LTS dependencies.
2. **Database Modeling & Identity Setup:** Implemented EF Core Code-First models, configured SQL Server with automatic SQLite fallback, created migrations, and seeded default Admin, Drivers, and Indian vehicles.
3. **Telemetry Pipeline & GPS Simulator:** Developed `TelemetryProcessingService`, `OsrmRoutingService`, `GpsSimulationManager`, and `VehicleTrackingHub` for live WebSocket streaming.
4. **Interactive Mapping & Dashboard UI:** Integrated Leaflet.js with OpenStreetMap, designed custom rotating vehicle SVG markers, and built the main KPI dashboard.
5. **Geofencing, Alerts & Trip Replay:** Implemented mathematical containment algorithms, real-time alert toast notifications, and historical polyline playback.
6. **Analytics, Dark Mode & Testing:** Built Chart.js dashboards, CSV data export, high-contrast dark theme styling, and verified the application with 22 automated unit and integration tests.

---

# CHAPTER 2: BRIEF DESCRIPTION OF THE WORK DONE

## 2.1 Position and Roles
I worked as a **Full-Stack .NET Developer** on this project. My primary responsibility was to design, develop, test, and document **FleetVision – Real-Time Vehicle Tracking System**.

My responsibilities included:
- Formulating the database schema and entity relationships using Entity Framework Core.
- Writing backend services in C# for telemetry processing, geofencing checks, and GPS simulation.
- Designing interactive user interfaces using Razor Views, Bootstrap 5, Leaflet.js, and Chart.js.
- Integrating SignalR WebSockets for sub-second communication between server and browser.
- Writing unit and integration test suites in xUnit to verify system reliability.

## 2.2 Activities and Equipment Handled
- **Programming Languages:** C# (.NET 8), SQL, JavaScript (ES6+), HTML5, CSS3.
- **Frameworks & Libraries:** ASP.NET Core MVC, ASP.NET Core Web API, Entity Framework Core 8, ASP.NET Core SignalR, Leaflet.js 1.9.4, Chart.js 4.4.1, SweetAlert2, Bootstrap 5.3.3.
- **Development Tools:** Visual Studio Code, .NET SDK, Git/GitHub, GitHub CLI (`gh`), Terminal.
- **Core Activities:**
  - Designed normalized database models and high-precision spatial columns.
  - Implemented the Haversine great-circle formula and Ray-Casting algorithm for boundary detection.
  - Created a 60 FPS HTML5 Canvas player for interactive 360-degree 3D BMW M6 inspection.
  - Built automated CSV report generation and printable fleet summaries.
  - Resolved dark mode visibility issues to ensure high-contrast readability across all screens.

## 2.3 Technical Challenges Faced and How They Were Tackled

### 1. Realistic Vehicle Movement Without Physical GPS Devices
- **Challenge:** Creating smooth, authentic road movement on genuine highways rather than straight-line or fake browser animations.
- **Solution:** Implemented `OsrmRoutingService` to fetch real driving routes from OpenStreetMap OSRM with geometric highway fallback. Built `GpsSimulationBackgroundService` which advances vehicles coordinate-by-coordinate every second.

### 2. Vehicle Heading and Marker Rotation
- **Challenge:** Vehicle icons looked unrealistic when moving along curves without facing the direction of travel.
- **Solution:** Calculated the spherical bearing angle between consecutive GPS waypoints using the trigonometric $\text{atan2}$ formula and rotated SVG markers dynamically using CSS transforms.

### 3. Real-Time Telemetry Without Page Refresh
- **Challenge:** HTTP polling overloaded the server and caused laggy, jumpy marker updates.
- **Solution:** Integrated ASP.NET Core SignalR WebSockets. When the server processes a location update, it pushes a `ReceiveTelemetry` event to connected browsers, where `requestAnimationFrame` smoothly interpolates marker positions.

### 4. Mathematical Geofence Boundary Detection
- **Challenge:** Efficiently detecting when a vehicle enters or exits complex circular and multi-point polygon zones.
- **Solution:** Implemented the Haversine formula for circular zones and the Ray-Casting algorithm for irregular polygons. Maintained an in-memory state transition dictionary to fire entry/exit alerts only when crossing boundaries.

### 5. Dark Mode Contrast and Text Visibility
- **Challenge:** In dark mode, Bootstrap 5 classes like `.text-body` and `.table` defaulted to dark charcoal or black text on dark surfaces, rendering content unreadable.
- **Solution:** Added `data-bs-theme="dark"` alongside custom CSS tokens in `site.css`, explicitly styling tables, form controls, badges, and modals with high-contrast text (`#f8fafc`).

## 2.4 Learning Outcomes
- Practical mastery of full-stack .NET 8 development, C# 12, and Clean Architecture.
- In-depth understanding of asynchronous programming, background workers (`IHostedService`), and SignalR WebSockets.
- Expertise in database modeling with Entity Framework Core, composite indexing, and cross-platform SQLite/SQL Server management.
- Hands-on experience with geospatial algorithms (Haversine formula, Ray-Casting, bearing calculations).
- Proficiency in frontend mapping using Leaflet.js, OpenStreetMap, and Canvas 2D image sequence animation.
- Experience with xUnit testing, GitHub version control, and professional technical documentation.

## 2.5 Data Architecture and Operational Metrics
Data architecture ensures high performance under heavy telemetry loads:
- **Vehicle Data Management:** Stores specifications, current fuel, maximum speed, health status, and assigned driver.
- **Time-Series Telemetry (VehicleLocations):** Indexed on `(VehicleId, RecordedAt DESC)` for sub-millisecond coordinate lookups.
- **Trip History & Analytics:** Tracks start/end times, total distance, average velocity, maximum speed, and fuel consumption.
- **Incident & Alert Logs:** Stores overspeeding incidents, geofence breaches, and SOS signals with acknowledgement statuses.
- **Maintenance Records:** Logs service dates, odometer readings, spare parts replacement, and expense records.

---

# CHAPTER 3: SYSTEM ARCHITECTURE, MODULES AND FUNCTIONALITY

## 3.1 Introduction
FleetVision provides specialized functional interfaces tailored to commercial fleet operations. The system ensures intuitive navigation, fast load times, real-time visual feedback, and clear data presentation.

---

## 3.2 Executive Fleet Command Dashboard (`/Dashboard`)
The main landing page for fleet managers provides immediate operational visibility:
- **KPI Metrics Cards:** Displays Total Fleet, Moving Vehicles (Green), Idle Vehicles (Amber), Offline Vehicles (Gray), Active Alerts (Red), and Total Distance Today (km).
- **Live Fleet Command Radar:** Embedded interactive Leaflet map showing all moving vehicles with animated pulse rings.
- **Fleet Status Distribution Chart:** Interactive Chart.js doughnut chart breaking down fleet status in real time.
- **Weekly Distance Travelled Chart:** Bar chart displaying daily kilometer trends over the past week.
- **Recent System Alerts & Trips:** Quick-access tables displaying the latest safety alerts and recently completed trips.

---

## 3.3 Live Interactive GPS Tracking Radar (`/Tracking`)
The primary monitoring console for real-time tracking:
- **Full-Screen Leaflet & OpenStreetMap View:** High-resolution map with zoom and pan controls.
- **Custom Vehicle Markers:** SVG truck and van icons colored by status (green for moving, yellow for idle, gray for offline) and rotated to match their actual road heading.
- **Smooth Marker Interpolation:** Marker coordinates glide smoothly between GPS points using browser animation loops rather than jumping abruptly.
- **Vehicle Detail Drawer:** Clicking any vehicle opens a slide-out drawer showing vehicle number, model, assigned driver, instant speed, heading degrees, fuel level gauge, coordinates, and quick links.
- **Geofence Overlays:** Semi-transparent colored polygons and circles displayed directly on the map showing depot boundaries and restricted zones.

---

## 3.4 Backend Live GPS Telemetry Simulator (`/Simulator`)
The control center for the built-in GPS movement engine:
- **Global Start, Pause & Reset Controls:** One-click buttons to control all simulated vehicles simultaneously.
- **Speed Multiplier Pills:** Switch between **1x (real-time), 2x, 5x, and 10x** speeds to quickly demonstrate multi-hour journeys across cities in minutes.
- **Individual Vehicle Cards:** Each vehicle displays its active route name, real-time speed, live coordinates, and a progress bar showing route completion percentage.
- **Vehicle Toggles:** Start, pause, or reset specific vehicles independently.
- **Bundled Real Highway Routes:** Includes 5 verified Indian highway corridors:
  - *Ludhiana GT Road to Ambala (NH-44)* (~95 km)
  - *Delhi NCR Ring Road & Expressway* (~22 km)
  - *Mumbai Western Express Highway* (~25 km)
  - *Bengaluru Electronic City Flyover* (~28 km)
  - *Chandigarh Industrial Transit Corridor* (~14 km)

---

## 3.5 Geofence Management & Boundary Detection (`/Geofences`)
Allows operators to create and manage digital safety boundaries:
- **Interactive Leaflet Map Drawing:** Click on the map to pre-fill center coordinates or view polygon boundaries.
- **Circular Geofences:** Specify center latitude, longitude, and radius in meters (e.g., 1500m around Ludhiana Logistics Hub).
- **Polygonal Geofences:** Multi-vertex boundaries for irregular city sectors and industrial corridors.
- **Active State Toggles:** Quickly enable or disable geofences without deleting them.
- **Automatic Crossing Alerts:** When a moving vehicle crosses a boundary, the server detects the event and fires a `GeofenceEntry` or `GeofenceExit` notification instantly.

---

## 3.6 Incident Alert Management & Emergency SOS Trigger (`/Alerts`)
Centralized hub for safety violations and driver emergencies:
- **Severity Classification:** Incidents categorized as **Critical (Red)**, **High (Orange)**, **Medium (Cyan)**, and **Low (Gray)**.
- **Filtering Bar:** Filter alerts by severity tab or specific vehicle.
- **Incident Acknowledge Workflow:** Mark alerts as reviewed with timestamp and manager name.
- **Demo SOS Panic Trigger:** An integrated button on the interface allowing operators to simulate a driver emergency beacon, firing an instant critical notification across the system.

---

## 3.7 Historical Trip Logging & Interactive Playback Engine (`/Trips`)
Allows operators to audit completed trips and replay vehicle journeys:
- **Trip History Table:** Summarizes trips with vehicle number, driver, start time, duration, distance (km), average speed, and fuel burned.
- **Route Playback Interface (`/Trips/Playback/{id}`):**
  - Displays the historical path as a blue polyline with green start pin and red destination flag.
  - **Animated Vehicle Marker:** Moves along the path retracing the historical journey.
  - **Timeline Scrubber Slider:** Scrub forward or backward to any point in the journey.
  - **Speed Selector:** Replay at 0.5x, 1x, 2x, or 5x playback speed.
  - **Waypoint Telemetry HUD:** Floating heads-up display showing exact recorded timestamp, instant speed, heading, and waypoint index.

---

## 3.8 Vehicle Fleet Management & Telemetry History (`/Vehicles`)
Complete inventory and telemetry management for all fleet assets:
- **Search & Pagination:** Filter vehicles by registration number, model, or vehicle type.
- **Vehicle Create & Edit:** Forms capturing registration number, manufacturer, fuel capacity, and speed limits.
- **Vehicle Details Page (`/Vehicles/Details/{id}`):**
  - Displays complete technical specifications and current fuel gauge.
  - Mini-map preview showing the vehicle's last known location.
  - Time-series table listing the latest 50 raw telemetry packets (timestamp, coordinates, speed, heading, and source).
- **Soft Deletion Safeguard:** Vehicles can be safely deactivated without losing historical telemetry logs.

---

## 3.9 Driver Management & Asset Allocation (`/Drivers`)
Manages human resources and vehicle assignments:
- **Driver Roster:** Lists drivers with full name, email, phone number, license number, and license expiry date.
- **Vehicle Assignment:** Assigns or reassigns commercial vehicles to specific drivers.
- **License Expiry Tracking:** Automatically highlights expiring licenses in red to prevent non-compliant driving.

---

## 3.10 Fleet Maintenance Logs & Expense Management (`/Maintenance`)
Ensures vehicle reliability and tracks maintenance expenditure:
- **Service Job Logging:** Form to log brake pad replacements, oil changes, engine tuning, and tire rotations.
- **Cost & Odometer Tracking:** Records service expenses in Rupees (₹) and vehicle odometer mileage.
- **Next Service Due Date:** Tracks upcoming inspection schedules and displays warnings when maintenance is due.

---

## 3.11 Fleet Intelligence, Analytics & Data Export (`/Analytics`)
Executive reporting module powered by Chart.js:
- **Total Fleet Mileage & Fuel Expenditure:** Computes total kilometers driven and estimated diesel cost based on standard fuel rates.
- **Distance Travelled by Vehicle:** Horizontal bar chart comparing workload across active vehicles.
- **Safety Incident Distribution:** Doughnut chart breaking down overspeeding, geofence breaches, and maintenance alerts.
- **Speed Profile Histogram:** Analyzes how often vehicles drive in different speed ranges (0-20, 20-40, 40-60, 60-80, 80+ km/h).
- **Fuel Burn by Vehicle Type:** Bar chart comparing fuel consumption across Heavy Trucks, Vans, Buses, and SUVs.
- **CSV Data Export:** One-click download button (`Export CSV`) that generates a downloadable spreadsheet of all fleet metrics for external reporting.

---

## 3.12 Authentication, Role-Based Access Control & 3D Interactive BMW M6 Visualizer (`/Account/Login`)
Secure gateway protecting fleet operations:
- **Role-Based Login:** Access tailored for **Fleet Administrators** (full control) and **Drivers** (view assigned vehicle only).
- **Quick Demo Fill Buttons:** One-click buttons to instantly populate demo credentials:
  - *Administrator:* `admin@fleetvision.com` / `Admin@123456`
  - *Driver:* `driver1@fleetvision.com` / `Driver@123456`
- **Interactive 3D BMW M6 Canvas Visualizer:** The login and registration screens feature a high-performance HTML5 `<canvas>` rendering 300 sequential HD video frames of a 3D BMW M6. Users can click and drag with mouse or touch to rotate the vehicle 360 degrees smoothly with momentum physics.

---

# CHAPTER 4: CONCLUSION AND FUTURE PERSPECTIVE

## 4.1 Conclusion
Through the development of **"FleetVision – Real-Time Vehicle Tracking and Fleet Intelligence System"**, I successfully applied theoretical concepts of computer science to a production-ready, full-stack enterprise web application.

The project enhanced my technical knowledge of **C#, ASP.NET Core MVC, Entity Framework Core, SignalR WebSockets, Leaflet.js, and Chart.js**. I gained practical experience in building a 4-tier Clean Architecture solution, creating an OpenStreetMap-driven GPS simulation engine, implementing spatial algorithms (Haversine and Ray-Casting), managing real-time data flows, and designing responsive, high-contrast dark mode interfaces.

Furthermore, this development process strengthened my problem-solving, debugging, database optimization, and application architecture skills. FleetVision provides a complete, modern, and realistic solution to real-world commercial transportation challenges, making fleet tracking accessible, reliable, and easy to demonstrate.

## 4.2 Key Observations
1. **Clean Architecture Promotes Maintainability:** Separating Core domain entities from Application logic, Infrastructure, and Web presentation makes code easier to test, debug, and scale.
2. **WebSockets are Crucial for Live Tracking:** Traditional HTTP polling wastes bandwidth and causes noticeable lag. SignalR WebSockets provide instant, sub-second telemetry updates with minimal server overhead.
3. **Server-Driven Simulation is Superior:** Running vehicle simulation inside a backend `BackgroundService` ensures that simulated vehicles follow the exact same validation, database persistence, and geofencing pipeline as real GPS devices.
4. **Spatial Mathematics Ensure Boundary Accuracy:** The Haversine formula provides accurate spherical distances on the Earth's curved surface, while the Ray-Casting algorithm accurately detects containment inside irregular polygonal geofences.
5. **High-Precision Decimal Types are Mandatory for GPS:** Using `DECIMAL(18,6)` prevents floating-point rounding errors and provides location accuracy down to approximately 11 centimeters.
6. **Dark Mode Requires Explicit Semantic Styling:** Relying on default framework styling can lead to low-contrast text. Synchronizing Bootstrap's `data-bs-theme="dark"` with custom CSS tokens guarantees readability across all screens.
7. **Automated Testing Guarantees Stability:** Unit and integration tests verify critical business logic (geofence math, heading calculations, and API security) before deployment.

## 4.3 Future Perspective
FleetVision can be expanded with advanced capabilities to further enhance its intelligence and commercial applicability:
- **AI-Based Predictive Maintenance:** Integrating Machine Learning (ML.NET) models to analyze harsh acceleration and braking patterns to predict mechanical failures before they happen.
- **OBD-II CAN-Bus Telematics:** Reading engine diagnostics, coolant temperature, battery voltage, and tire pressure directly from vehicle diagnostic ports.
- **Automated Route Optimization:** Integrating Dijkstra or Genetic Vehicle Routing Algorithms (VRP) to automatically suggest the most fuel-efficient delivery sequences.
- **Driver Mobile Application:** Developing native Flutter or .NET MAUI mobile apps allowing drivers to receive dispatch assignments, log rest breaks, and report deliveries with digital signatures.
- **Cloud Deployment:** Deploying the application on Microsoft Azure with Azure SQL Database and Azure SignalR Service for global scalability and high availability.
- **IoT Smart Cargo Sensors:** Integrating Bluetooth Low Energy (BLE) temperature and humidity sensors inside refrigerated trailers for cold-chain compliance monitoring.

---

# REFERENCES

1. Microsoft Official Documentation – ASP.NET Core: https://learn.microsoft.com/en-us/aspnet/core/
2. Microsoft Official Documentation – C# Programming Guide: https://learn.microsoft.com/en-us/dotnet/csharp/
3. Microsoft Official Documentation – Entity Framework Core: https://learn.microsoft.com/en-us/ef/core/
4. Microsoft Official Documentation – ASP.NET Core SignalR: https://learn.microsoft.com/en-us/aspnet/core/signalr/introduction
5. Microsoft SQL Server Technical Documentation: https://learn.microsoft.com/en-us/sql/sql-server/
6. Leaflet.js Interactive Maps API Reference: https://leafletjs.com/reference.html
7. OpenStreetMap Project & OSRM Routing Engine: https://www.openstreetmap.org/ & http://project-osrm.org/
8. Chart.js Data Visualization Library Documentation: https://www.chartjs.org/docs/
9. Bootstrap 5.3 Documentation & Dark Mode Guide: https://getbootstrap.com/docs/5.3/
10. MDN Web Docs – HTML5 Canvas and Web APIs: https://developer.mozilla.org/en-US/docs/Web/API/Canvas_API
