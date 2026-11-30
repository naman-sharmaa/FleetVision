import os
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.enum.text import PP_ALIGN
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE

def create_deck():
    prs = Presentation()
    # 16:9 Widescreen
    prs.slide_width = Inches(13.333)
    prs.slide_height = Inches(7.5)
    blank_layout = prs.slide_layouts[6]

    # Theme Colors
    BG_DARK = RGBColor(11, 17, 32)        # #0b1120
    CARD_BG = RGBColor(26, 38, 57)        # #1a2639
    CARD_BORDER = RGBColor(45, 62, 88)    # #2d3e58
    TEXT_LIGHT = RGBColor(248, 250, 252)  # #f8fafc
    TEXT_MUTED = RGBColor(148, 163, 184)  # #94a3b8
    ACCENT_BLUE = RGBColor(37, 99, 235)   # #2563eb
    ACCENT_CYAN = RGBColor(6, 182, 212)   # #06b6d4
    ACCENT_GREEN = RGBColor(16, 185, 129) # #10b981
    ACCENT_AMBER = RGBColor(245, 158, 11) # #f59e0b

    def add_background(slide):
        bg = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, Inches(13.333), Inches(7.5))
        bg.fill.solid()
        bg.fill.fore_color.rgb = BG_DARK
        bg.line.fill.background()
        return bg

    def add_header(slide, title, category="FLEETVISION ENTERPRISE PLATFORM"):
        cat_box = slide.shapes.add_textbox(Inches(0.8), Inches(0.4), Inches(11.7), Inches(0.4))
        tf_cat = cat_box.text_frame
        tf_cat.word_wrap = True
        p_cat = tf_cat.paragraphs[0]
        p_cat.text = category.upper()
        p_cat.font.size = Pt(11)
        p_cat.font.bold = True
        p_cat.font.color.rgb = ACCENT_CYAN

        title_box = slide.shapes.add_textbox(Inches(0.8), Inches(0.75), Inches(11.7), Inches(0.7))
        tf_title = title_box.text_frame
        tf_title.word_wrap = True
        p_title = tf_title.paragraphs[0]
        p_title.text = title
        p_title.font.size = Pt(24)
        p_title.font.bold = True
        p_title.font.color.rgb = TEXT_LIGHT

    def add_card(slide, left, top, width, height, title, items):
        card = slide.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(left), Inches(top), Inches(width), Inches(height))
        card.fill.solid()
        card.fill.fore_color.rgb = CARD_BG
        card.line.color.rgb = CARD_BORDER
        card.line.width = Pt(1.5)

        tb = slide.shapes.add_textbox(Inches(left + 0.25), Inches(top + 0.2), Inches(width - 0.5), Inches(height - 0.4))
        tf = tb.text_frame
        tf.word_wrap = True

        p_t = tf.paragraphs[0]
        p_t.text = title
        p_t.font.size = Pt(16)
        p_t.font.bold = True
        p_t.font.color.rgb = ACCENT_CYAN
        p_t.space_after = Pt(10)

        for item in items:
            p = tf.add_paragraph()
            p.text = "• " + item
            p.font.size = Pt(12)
            p.font.color.rgb = TEXT_LIGHT
            p.space_after = Pt(6)

    # -------------------------------------------------------------------------
    # SLIDE 1: Title Slide
    # -------------------------------------------------------------------------
    s1 = prs.slides.add_slide(blank_layout)
    add_background(s1)

    tbox = s1.shapes.add_textbox(Inches(1.0), Inches(1.5), Inches(11.3), Inches(3.0))
    tf1 = tbox.text_frame
    tf1.word_wrap = True

    p0 = tf1.paragraphs[0]
    p0.text = "B.TECH. COMPUTER SCIENCE & ENGINEERING CAPSTONE PROJECT"
    p0.font.size = Pt(13)
    p0.font.bold = True
    p0.font.color.rgb = ACCENT_CYAN
    p0.space_after = Pt(12)

    p1 = tf1.add_paragraph()
    p1.text = "FleetVision: Real-Time Vehicle Tracking & Fleet Intelligence System"
    p1.font.size = Pt(32)
    p1.font.bold = True
    p1.font.color.rgb = TEXT_LIGHT
    p1.space_after = Pt(10)

    p2 = tf1.add_paragraph()
    p2.text = "Production-Ready Full-Stack ASP.NET Core (.NET 8 LTS) Platform with Live GPS Road Simulation"
    p2.font.size = Pt(16)
    p2.font.color.rgb = ACCENT_GREEN

    # Info Card at Bottom
    c1 = s1.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(1.0), Inches(4.8), Inches(11.3), Inches(1.8))
    c1.fill.solid()
    c1.fill.fore_color.rgb = CARD_BG
    c1.line.color.rgb = CARD_BORDER

    infobox = s1.shapes.add_textbox(Inches(1.3), Inches(4.95), Inches(10.7), Inches(1.5))
    tfi = infobox.text_frame
    tfi.word_wrap = True

    pi1 = tfi.paragraphs[0]
    pi1.text = "Presented by: Palki  |  Registration No: 12313843"
    pi1.font.size = Pt(15)
    pi1.font.bold = True
    pi1.font.color.rgb = TEXT_LIGHT
    pi1.space_after = Pt(6)

    pi2 = tfi.add_paragraph()
    pi2.text = "Department of Computer Science & Engineering, Lovely Professional University, Phagwara, Punjab"
    pi2.font.size = Pt(13)
    pi2.font.color.rgb = TEXT_MUTED
    pi2.space_after = Pt(4)

    pi3 = tfi.add_paragraph()
    pi3.text = "GitHub Repository: https://github.com/naman-sharmaa/FleetVision"
    pi3.font.size = Pt(12)
    pi3.font.color.rgb = ACCENT_CYAN

    s1.notes_slide.notes_text_frame.text = (
        "Welcome everyone. Today I am presenting FleetVision, an enterprise-grade real-time vehicle tracking "
        "and fleet intelligence platform built from scratch in C# and ASP.NET Core 8 LTS. It addresses the critical "
        "challenges in logistics and telematics, offering live GPS tracking, mathematical geofencing, and a "
        "built-in realistic GPS simulator following real OpenStreetMap road networks."
    )

    # -------------------------------------------------------------------------
    # SLIDE 2: Problem Statement & Motivation
    # -------------------------------------------------------------------------
    s2 = prs.slides.add_slide(blank_layout)
    add_background(s2)
    add_header(s2, "Problem Statement & Industry Motivation", "BACKGROUND & CONTEXT")

    add_card(s2, 0.8, 1.8, 5.6, 5.0, "Operational Dilemmas in Fleet Logistics", [
        "Information Asymmetry: Inability of fleet managers to know exact vehicle coordinates, engine ignition status, and driver behavior in real time.",
        "Unauthorized Detours: Route deviations and unmonitored commercial zone breaches causing delays and delivery losses.",
        "Safety & Reckless Driving: Severe overspeeding and prolonged idling burning excess diesel and accelerating vehicle degradation.",
        "Delayed Incident Response: Lack of automated distress alerts when drivers face emergencies on remote highway routes."
    ])

    add_card(s2, 6.9, 1.8, 5.6, 5.0, "The Demonstration & Prototyping Bottleneck", [
        "Hardware Dependency: Traditional telematics development requires expensive physical GPS hardware trackers, SIM cards, and fleet vehicles.",
        "Unrealistic Mockups: Most prototypes rely on static dashboards or fake frontend timers that fail to test actual server concurrency and database indexing.",
        "Project Goal: Build a production-ready application with a backend-driven Live GPS Simulator that moves vehicles along real road networks without physical hardware.",
        "Universal Applicability: Fully prepared to ingest real IoT telematics hardware streams with zero code changes."
    ])

    s2.notes_slide.notes_text_frame.text = (
        "In commercial logistics, tracking vehicles manually creates blind spots, safety risks, and excessive fuel waste. "
        "Furthermore, developers face a major obstacle: you cannot easily test or demonstrate fleet software without "
        "buying dozens of physical GPS devices. FleetVision solves both problems: it provides an industrial command "
        "platform and includes an authentic backend GPS simulator following real road corridors."
    )

    # -------------------------------------------------------------------------
    # SLIDE 3: Proposed Solution & Core Innovation
    # -------------------------------------------------------------------------
    s3 = prs.slides.add_slide(blank_layout)
    add_background(s3)
    add_header(s3, "Proposed Solution & Key Innovation", "SYSTEM OVERVIEW")

    add_card(s3, 0.8, 1.8, 3.6, 5.0, "Centralized Command Center", [
        "Executive Dashboard: Real-time KPI statistics (Total Fleet, Moving, Idle, Parked, Active Incidents).",
        "Sub-Second Live Streaming: Pushes telemetry packets to client browsers using SignalR WebSockets without page reload.",
        "Interactive Leaflet Maps: High-resolution OpenStreetMap cartography with smooth marker ease-out interpolation at 60 FPS."
    ])

    add_card(s3, 4.8, 1.8, 3.6, 5.0, "Authentic GPS Simulator (Core Innovation)", [
        "Server-Driven Engine: Runs as an ASP.NET Core IHostedService ticking once every second.",
        "OpenStreetMap OSRM Routing: Traverses genuine highway coordinates (GT Road, Mumbai, Delhi, Bengaluru).",
        "Dynamic Bearing Calculation: Uses spherical atan2 trigonometry to rotate vehicle SVG icons in real time.",
        "Speed Multipliers: 1x, 2x, 5x, 10x simulation acceleration for rapid journey demonstration."
    ])

    add_card(s3, 8.8, 1.8, 3.6, 5.0, "Hardware-Ready Pipeline", [
        "Standardized Telemetry Schema: JSON payload capturing vehicle, lat/long, speed, heading, fuel, and ignition.",
        "Device Ingestion REST API: Secure endpoint POST /api/telemetry/ingest protected by X-API-KEY header.",
        "Unified Architecture: Simulator and physical hardware use the identical processing, geofencing, and alerting pipeline."
    ])

    s3.notes_slide.notes_text_frame.text = (
        "Here are the three pillars of FleetVision: First, an executive operations dashboard with sub-second SignalR "
        "streaming. Second, our core innovation: a server-side GPS simulator using genuine OpenStreetMap road geometries "
        "with realistic speed variations and heading rotation. Third, a hardware-ready REST API allowing seamless "
        "plug-and-play for physical GPS devices like Teltonika or Queclink."
    )

    # -------------------------------------------------------------------------
    # SLIDE 4: Technology Stack & Clean Architecture
    # -------------------------------------------------------------------------
    s4 = prs.slides.add_slide(blank_layout)
    add_background(s4)
    add_header(s4, "Technology Stack & Clean Architecture", "SYSTEM ARCHITECTURE")

    add_card(s4, 0.8, 1.8, 5.6, 5.0, "Full-Stack Technology Matrix", [
        "Backend Runtime: C# 12 | ASP.NET Core 8.0 LTS (MVC & Web API).",
        "Persistence & ORM: Entity Framework Core 8 with Code-First migrations and high-precision spatial columns (DECIMAL 18,6).",
        "Database Engines: Dual-provider architecture (Microsoft SQL Server production ready with zero-config SQLite fallback).",
        "Real-Time Hub: ASP.NET Core SignalR (WebSockets, SSE, Long Polling).",
        "Frontend & Mapping: Razor Views, Bootstrap 5.3 (High-Contrast Dark Mode), Leaflet.js 1.9.4, Chart.js 4.4.1, HTML5 Canvas 3D Player."
    ])

    add_card(s4, 6.9, 1.8, 5.6, 5.0, "4-Tier Clean Architecture", [
        "FleetVision.Core: Pure domain entities (Vehicle, Driver, Trip, Geofence, Alert), Enums, DTOs, and Interfaces. Zero external dependencies.",
        "FleetVision.Application: Telemetry processing pipeline, OSRM routing HTTP client, GpsSimulationManager, and SignalR Hub.",
        "FleetVision.Infrastructure: ApplicationDbContext, EF Core mappings, composite indexing, Identity stores, and automated seed data.",
        "FleetVision.Web: Thin MVC Controllers, REST API endpoints, Razor views, high-contrast dark theme CSS engine, and client-side map scripts."
    ])

    s4.notes_slide.notes_text_frame.text = (
        "FleetVision is engineered according to Clean Architecture principles across four distinct projects. "
        "The Core project has zero external dependencies. The Application project holds our business logic and "
        "SignalR hubs. The Infrastructure project manages our EF Core database with automatic SQLite and SQL Server "
        "support. Finally, the Web presentation layer delivers our responsive Razor views and Leaflet mapping engine."
    )

    # -------------------------------------------------------------------------
    # SLIDE 5: Live GPS Simulator & Spatial Mathematics
    # -------------------------------------------------------------------------
    s5 = prs.slides.add_slide(blank_layout)
    add_background(s5)
    add_header(s5, "Live GPS Simulator & Spatial Mathematics", "CORE ALGORITHMS")

    add_card(s5, 0.8, 1.8, 5.6, 5.0, "Simulation Engine & Road Traversal", [
        "BackgroundService Clock: GpsSimulationBackgroundService runs periodic 1-second ticks on the ASP.NET Core server.",
        "OSRM Road Intelligence: Fetches actual driving route coordinates from OpenStreetMap OSRM with geometric highway curves fallback.",
        "Authentic Kinematics: Vehicles accelerate, decelerate around road bends, and idle realistically at intersections.",
        "Pre-Seeded Real Routes: Includes GT Road NH-44 (Ludhiana-Ambala), Delhi Ring Road, Mumbai Western Express, Bengaluru Electronic City, and Chandigarh Transit."
    ])

    add_card(s5, 6.9, 1.8, 5.6, 5.0, "Spherical Trigonometry & Heading Calculation", [
        "Dynamic Bearing Calculation: Evaluates vehicle orientation angle theta relative to True North between consecutive waypoints:",
        "Mathematical Formula: y = sin(delta_lon) * cos(lat2); x = cos(lat1)*sin(lat2) - sin(lat1)*cos(lat2)*cos(delta_lon); theta = atan2(y, x).",
        "Angle Normalization: Normalized to 0° - 360° and broadcast via SignalR.",
        "Client SVG Rotation: Applied directly via CSS matrix transforms (transform: rotate(${heading}deg)) for realistic visual orientation."
    ])

    s5.notes_slide.notes_text_frame.text = (
        "Let's look at the mathematics behind the simulation. The server advances vehicles along authentic highway "
        "waypoints once per second. To make vehicle icons rotate realistically into curves, we calculate the spherical "
        "bearing angle between coordinates using the atan2 trigonometric formula, normalize it to 0-360 degrees, and "
        "push it via WebSockets so the Leaflet SVG marker rotates dynamically."
    )

    # -------------------------------------------------------------------------
    # SLIDE 6: Intelligent Geofencing & Smart Alerts
    # -------------------------------------------------------------------------
    s6 = prs.slides.add_slide(blank_layout)
    add_background(s6)
    add_header(s6, "Intelligent Geofencing & Smart Alert Engine", "SPATIAL INTELLIGENCE")

    add_card(s6, 0.8, 1.8, 5.6, 5.0, "Mathematical Geofencing Algorithms", [
        "Circular Geofences (Haversine Formula): Calculates great-circle distance d between vehicle and depot center. If d <= Radius, vehicle is contained.",
        "Polygonal Geofences (Ray-Casting Algorithm): Casts a horizontal ray from vehicle coordinates to infinity. Odd number of edge intersections indicates containment; even intersections indicates exterior.",
        "State Transition Machine: In-memory containment dictionary tracks transitions between Inside and Outside states to prevent duplicate alerts.",
        "Boundary Events: Automatically fires GeofenceEntry or GeofenceExit alert events pushed instantly via SignalR."
    ])

    add_card(s6, 6.9, 1.8, 5.6, 5.0, "Automated Safety & Incident Alerts", [
        "Overspeeding Detection: Compares telemetry speed against vehicle maximum limits and triggers High Severity warnings.",
        "Prolonged Idling Alert: Flags vehicles with ignition on but stationary for longer than allowed threshold (saves fuel).",
        "Driver SOS Emergency Beacon: Dedicated panic button triggers immediate critical alarms with audio/visual notifications.",
        "Alert Management Console: Severity tabs (Critical, High, Medium, Low), incident acknowledgment workflow, and map locators."
    ])

    s6.notes_slide.notes_text_frame.text = (
        "Geofencing is essential for commercial transport. We implemented two mathematical models: the Haversine formula "
        "for circular depot radii and the Ray-Casting algorithm for multi-point polygon boundaries. A state machine detects "
        "exact boundary crossings, automatically firing entry and exit alerts. Furthermore, our alert engine monitors "
        "speed violations and provides an emergency SOS panic button for driver safety."
    )

    # -------------------------------------------------------------------------
    # SLIDE 7: Trip Lifecycle Automation & Route Playback
    # -------------------------------------------------------------------------
    s7 = prs.slides.add_slide(blank_layout)
    add_background(s7)
    add_header(s7, "Trip Lifecycle Automation & Interactive Playback", "JOURNEY AUDITING")

    add_card(s7, 0.8, 1.8, 5.6, 5.0, "Automated Trip Lifecycle Engine", [
        "Autonomous Trip Initialization: Automatically detects trip start when vehicle speed exceeds 5 km/h with ignition active.",
        "Dynamic Metric Accumulation: Incrementally computes total distance travelled, average speed, peak velocity, and estimated diesel consumption.",
        "Auto-Completion: Concludes and archives trips when vehicle remains stationary with ignition off for over 5 minutes.",
        "Trip Audit Table: Complete summary of completed and in-progress trips with driver, vehicle, duration, and efficiency metrics."
    ])

    add_card(s7, 6.9, 1.8, 5.6, 5.0, "Interactive Route Playback Console (/Trips/Playback)", [
        "Historical Polyline Mapping: Visualizes the entire journey path on Leaflet with green start pin and red destination flag.",
        "Animated Vehicle Marker: Smoothly retraces the historical trip along route waypoints.",
        "Interactive Timeline Scrubber: Range slider allows operators to scrub backward and forward to inspect any point in time.",
        "Variable Speed Controls: Replay journey at 0.5x, 1x, 2x, or 5x playback acceleration.",
        "Waypoint Telemetry HUD: Real-time heads-up display showing exact historical timestamp, speed, heading, and waypoint index."
    ])

    s7.notes_slide.notes_text_frame.text = (
        "Trips are automatically managed by our lifecycle engine: as soon as a vehicle moves above 5 km/h, a trip begins. "
        "When completed, managers can open the Route Playback tool. It draws the historical polyline on Leaflet, animates "
        "the vehicle marker along the route, and provides a timeline slider and speed multipliers with a real-time HUD."
    )

    # -------------------------------------------------------------------------
    # SLIDE 8: Fleet Operations, Maintenance & 3D Visualizer
    # -------------------------------------------------------------------------
    s8 = prs.slides.add_slide(blank_layout)
    add_background(s8)
    add_header(s8, "Fleet Operations, Maintenance & 3D Visualizer", "OPERATIONAL MODULES")

    add_card(s8, 0.8, 1.8, 3.6, 5.0, "Vehicles & Drivers CRUD", [
        "Vehicle Registry: Full inventory management with registration numbers, fuel capacities, and speed limit configurations.",
        "Driver Management: Driver profiles, phone contacts, license numbers, and license expiry tracking with automatic warnings.",
        "Vehicle Details View: Mini-map preview, technical specifications, and raw time-series telemetry table of recent packets."
    ])

    add_card(s8, 4.8, 1.8, 3.6, 5.0, "Preventive Maintenance", [
        "Service Job Logging: Records brake replacements, oil changes, tire rotations, and engine tuning.",
        "Financial Accounting: Tracks maintenance expenditure in Rupees (₹) and vehicle odometer readings.",
        "Inspection Deadlines: Schedules next service due dates with automated warnings to prevent highway breakdowns."
    ])

    add_card(s8, 8.8, 1.8, 3.6, 5.0, "Interactive 3D BMW M6 Player", [
        "HTML5 Canvas Visualizer: Featured on the authentication and login portal (/Account/Login).",
        "300-Frame HD Sequence: Smooth 60 FPS rendering from high-definition video frame assets.",
        "360-Degree Drag Physics: Allows users to click and drag with mouse or touch to rotate the 3D vehicle smoothly."
    ])

    s8.notes_slide.notes_text_frame.text = (
        "FleetVision provides complete administrative modules: vehicle specs with soft-delete safety, driver management "
        "with license expiration warnings, and preventive maintenance tracking with cost accounting in Rupees. "
        "On the authentication portal, we also integrated an interactive 3D BMW M6 Canvas player that lets users "
        "inspect the vehicle across 300 rotational frames at 60 frames per second."
    )

    # -------------------------------------------------------------------------
    # SLIDE 9: Analytics, Testing & Quality Assurance
    # -------------------------------------------------------------------------
    s9 = prs.slides.add_slide(blank_layout)
    add_background(s9)
    add_header(s9, "Analytics, Testing & Quality Assurance", "VERIFICATION")

    add_card(s9, 0.8, 1.8, 5.6, 5.0, "Executive Fleet Analytics (/Analytics)", [
        "Visual Fleet Intelligence: Powered by Chart.js 4.4 with responsive dark/light themes.",
        "Distance Comparison Chart: Horizontal bar chart comparing workload across active commercial vehicles.",
        "Speed Profile Histogram: Breaks down driving habits across velocity brackets (0-20, 20-40, 40-60, 60-80, 80+ km/h).",
        "Fuel Burn Economics: Bar chart comparing fuel consumption across Heavy Trucks, Vans, Buses, and SUVs.",
        "One-Click CSV Export: Streams live fleet metrics into a downloadable spreadsheet report."
    ])

    add_card(s9, 6.9, 1.8, 5.6, 5.0, "Rigorous Automated Test Suite (22/22 Passed)", [
        "12 Unit Tests (FleetVision.UnitTests): Validates Haversine distance math, Ray-Casting point containment, atan2 heading calculation, and Identity user entities.",
        "10 Integration Tests (FleetVision.IntegrationTests): Full ASP.NET Core TestServer HTTP verification covering Login, Vehicles API, Tracking API, Simulator Status, Geofences API, Alerts API, and Trips API.",
        "Device Security Test: Verifies that hardware ingestion requests without X-API-KEY are immediately rejected with 401 Unauthorized.",
        "Pass Rate: 100% (22 of 22 tests passing in under 4 seconds)."
    ])

    s9.notes_slide.notes_text_frame.text = (
        "For quality assurance, our solution includes 22 automated unit and integration tests with a 100% pass rate. "
        "We tested our mathematical formulas against real highway distances and verified our REST API endpoints using "
        "the ASP.NET Core TestServer. Furthermore, our analytics module provides interactive Chart.js graphs and one-click "
        "CSV report downloads."
    )

    # -------------------------------------------------------------------------
    # SLIDE 10: Conclusion & Future Roadmap
    # -------------------------------------------------------------------------
    s10 = prs.slides.add_slide(blank_layout)
    add_background(s10)
    add_header(s10, "Conclusion & Future Roadmap", "PROJECT CONCLUSION")

    add_card(s10, 0.8, 1.8, 5.6, 5.0, "Project Summary & Achievements", [
        "Complete Full-Stack Platform: Production-ready ASP.NET Core 8 application with zero disconnected screens or placeholders.",
        "Zero Hardware Bottleneck: Demonstrates realistic road-network vehicle movement using our built-in GPS simulation engine.",
        "Sub-Second Real-Time Response: Instantaneous updates powered by SignalR WebSockets and smooth marker interpolation.",
        "Enterprise Quality: Clean Architecture, high-contrast dark mode, automated seeding with Indian vehicles, and 100% passing tests.",
        "Open-Source GitHub Repository: Fully committed and pushed to https://github.com/naman-sharmaa/FleetVision."
    ])

    add_card(s10, 6.9, 1.8, 5.6, 5.0, "Future Enhancement Roadmap", [
        "AI Predictive Maintenance (ML.NET): Supervised machine learning models predicting brake pad wear and engine failures from aggressive driving patterns.",
        "OBD-II CAN-Bus Telematics: Real-time reading of Diagnostic Trouble Codes (DTC), coolant temperature, and tire pressure.",
        "Automated Route Optimization: Integration of genetic algorithms or Dijkstra-based Vehicle Routing Problems (VRP) to optimize multi-stop delivery routes.",
        "Mobile App Development: Cross-platform Flutter / .NET MAUI mobile app for drivers with dispatch notices and digital proof of delivery.",
        "Thank You! Questions & Discussion."
    ])

    s10.notes_slide.notes_text_frame.text = (
        "In conclusion, FleetVision successfully bridges the gap between academic computer science and industrial "
        "fleet telematics. It delivers an enterprise-grade tracking platform that works out-of-the-box without physical "
        "hardware, yet is 100% ready for real IoT deployment. Thank you for your time, and I am now open to any questions."
    )

    output_path = "/Users/namansharma/Desktop/402CA3/docs/FleetVision_Presentation.pptx"
    prs.save(output_path)
    print(f"Presentation saved successfully to: {output_path}")

if __name__ == "__main__":
    create_deck()
