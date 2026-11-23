/**
 * FleetVision Enterprise Live Tracking Engine
 * SignalR Real-Time Telemetry with Leaflet Smooth Marker Interpolation
 */

class LiveTrackingMap {
  constructor(containerId, options = {}) {
    this.containerId = containerId;
    this.options = options;
    this.map = null;
    this.markers = new Map(); // vehicleId -> { marker, animId, startPos, endPos, startTime, duration, startHeading, endHeading }
    this.geofenceLayers = [];
    this.selectedVehicleId = null;
    this.statusFilter = 'all';
    this.signalRConnection = null;
    this.vehicleData = new Map();

    this.init();
  }

  async init() {
    this.initMap();
    await this.loadGeofences();
    await this.loadInitialVehicles();
    this.initSignalR();
    this.bindControls();
  }

  initMap() {
    // Default center Punjab/North India corridor
    this.map = L.map(this.containerId, {
      zoomControl: true,
      attributionControl: true
    }).setView([30.9010, 75.8573], 9);

    // OpenStreetMap Tile Layer with dark/light mode tile filter
    this.tileLayer = L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 19,
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
    }).addTo(this.map);

    // Sync tile brightness with theme
    this.updateTileFilter(document.documentElement.getAttribute('data-theme'));
    window.addEventListener('themeChanged', (e) => this.updateTileFilter(e.detail.theme));
  }

  updateTileFilter(theme) {
    const mapEl = document.getElementById(this.containerId);
    if (!mapEl) return;
    if (theme === 'dark') {
      mapEl.classList.add('map-dark-tiles');
    } else {
      mapEl.classList.remove('map-dark-tiles');
    }
  }

  createVehicleIcon(vehicle) {
    const isMoving = vehicle.status === 1 || vehicle.status === 'Moving';
    const isIdle = vehicle.status === 2 || vehicle.status === 'Idle';
    const color = isMoving ? '#10b981' : isIdle ? '#f59e0b' : '#64748b';
    const heading = vehicle.heading || 0;

    const html = `
      <div class="custom-vehicle-marker" id="marker-${vehicle.vehicleId}" style="text-align: center;">
        <div class="marker-badge" style="background: rgba(15, 23, 42, 0.85); color: #fff; padding: 2px 6px; border-radius: 4px; font-size: 10px; font-weight: bold; white-space: nowrap; border: 1px solid ${color}; box-shadow: 0 2px 4px rgba(0,0,0,0.3); margin-bottom: 2px;">
          ${vehicle.vehicleNumber} (${Math.round(vehicle.speed || 0)} km/h)
        </div>
        <div class="marker-pointer" style="display: inline-block; width: 34px; height: 34px; border-radius: 50%; background: ${color}; border: 3px solid #ffffff; box-shadow: 0 4px 10px rgba(0,0,0,0.4); display: flex; align-items: center; justify-content: center; transform: rotate(${heading}deg); transition: transform 0.4s ease;">
          <i class="bi bi-arrow-up-circle-fill text-white" style="font-size: 20px;"></i>
        </div>
      </div>
    `;

    return L.divIcon({
      className: 'vehicle-div-icon',
      html: html,
      iconSize: [80, 56],
      iconAnchor: [40, 48],
      popupAnchor: [0, -48]
    });
  }

  async loadInitialVehicles() {
    try {
      const response = await fetch('/api/tracking/live');
      if (response.ok) {
        const vehicles = await response.json();
        vehicles.forEach(v => this.upsertVehicleMarker(v, false));
        this.fitAllVehicles();
      }
    } catch (err) {
      console.error('Failed to load initial vehicles:', err);
    }
  }

  async loadGeofences() {
    try {
      const response = await fetch('/api/geofences');
      if (response.ok) {
        const geofences = await response.json();
        geofences.forEach(g => this.renderGeofence(g));
      }
    } catch (err) {
      console.error('Failed to load geofences:', err);
    }
  }

  renderGeofence(g) {
    if (!g.isActive) return;
    const isRestricted = g.geofenceType === 2 || g.geofenceType === 'RestrictedZone';
    const color = isRestricted ? '#ef4444' : '#3b82f6';

    if (g.shapeType === 1 || g.shapeType === 'Circle') {
      const circle = L.circle([g.centerLatitude, g.centerLongitude], {
        color: color,
        fillColor: color,
        fillOpacity: 0.15,
        weight: 2,
        radius: g.radius
      }).addTo(this.map);

      circle.bindTooltip(`<b>${g.name}</b><br>${isRestricted ? 'Restricted Zone' : 'Logistics Hub'} (${g.radius}m)`, { sticky: true });
      this.geofenceLayers.push(circle);
    } else if ((g.shapeType === 2 || g.shapeType === 'Polygon') && g.polygonCoordinates) {
      try {
        const coords = typeof g.polygonCoordinates === 'string' ? JSON.parse(g.polygonCoordinates) : g.polygonCoordinates;
        const polygon = L.polygon(coords, {
          color: color,
          fillColor: color,
          fillOpacity: 0.15,
          weight: 2
        }).addTo(this.map);

        polygon.bindTooltip(`<b>${g.name}</b><br>${isRestricted ? 'Restricted Polygon Zone' : 'Permitted Area'}`, { sticky: true });
        this.geofenceLayers.push(polygon);
      } catch (e) {
        console.error('Failed to parse polygon coords', e);
      }
    }
  }

  upsertVehicleMarker(vehicle, animate = true) {
    this.vehicleData.set(vehicle.vehicleId, vehicle);

    // Apply filter
    if (this.statusFilter !== 'all') {
      const isMoving = vehicle.status === 1 || vehicle.status === 'Moving';
      const isIdle = vehicle.status === 2 || vehicle.status === 'Idle';
      const isOffline = vehicle.status === 0 || vehicle.status === 'Offline';

      if (this.statusFilter === 'moving' && !isMoving) return;
      if (this.statusFilter === 'idle' && !isIdle) return;
      if (this.statusFilter === 'offline' && !isOffline) return;
    }

    const lat = vehicle.latitude;
    const lng = vehicle.longitude;
    const heading = vehicle.heading || 0;

    if (!this.markers.has(vehicle.vehicleId)) {
      // Create new marker
      const marker = L.marker([lat, lng], {
        icon: this.createVehicleIcon(vehicle)
      }).addTo(this.map);

      marker.on('click', () => this.selectVehicle(vehicle.vehicleId));

      this.markers.set(vehicle.vehicleId, {
        marker: marker,
        currentLat: lat,
        currentLng: lng,
        currentHeading: heading,
        animId: null
      });
    } else {
      const item = this.markers.get(vehicle.vehicleId);

      // Smooth position interpolation over animation duration (approx 800ms)
      if (animate && (item.currentLat !== lat || item.currentLng !== lng)) {
        this.animateMarker(vehicle.vehicleId, item.currentLat, item.currentLng, lat, lng, item.currentHeading, heading, vehicle);
      } else {
        item.marker.setLatLng([lat, lng]);
        item.marker.setIcon(this.createVehicleIcon(vehicle));
        item.currentLat = lat;
        item.currentLng = lng;
        item.currentHeading = heading;
      }
    }

    // Update details drawer if currently selected
    if (this.selectedVehicleId === vehicle.vehicleId) {
      this.updateVehicleDrawer(vehicle);
    }
  }

  animateMarker(vehicleId, startLat, startLng, endLat, endLng, startHdg, endHdg, vehicle) {
    const item = this.markers.get(vehicleId);
    if (!item) return;

    if (item.animId) {
      cancelAnimationFrame(item.animId);
    }

    const duration = 900; // ms
    const startTime = performance.now();

    const frame = (now) => {
      const elapsed = now - startTime;
      const progress = Math.min(elapsed / duration, 1);
      
      // Linear or Ease-Out interpolation
      const ease = 1 - Math.pow(1 - progress, 3);

      const curLat = startLat + (endLat - startLat) * ease;
      const curLng = startLng + (endLng - startLng) * ease;
      
      // Heading shortest path interpolation
      let diff = ((endHdg - startHdg + 180) % 360) - 180;
      if (diff < -180) diff += 360;
      const curHdg = (startHdg + diff * ease + 360) % 360;

      item.marker.setLatLng([curLat, curLng]);
      
      // Update heading arrow rotation inside icon
      const markerEl = document.getElementById(`marker-${vehicleId}`);
      if (markerEl) {
        const pointer = markerEl.querySelector('.marker-pointer');
        if (pointer) pointer.style.transform = `rotate(${curHdg}deg)`;
        const badge = markerEl.querySelector('.marker-badge');
        if (badge) badge.innerText = `${vehicle.vehicleNumber} (${Math.round(vehicle.speed || 0)} km/h)`;
      }

      if (progress < 1) {
        item.animId = requestAnimationFrame(frame);
      } else {
        item.currentLat = endLat;
        item.currentLng = endLng;
        item.currentHeading = endHdg;
        item.marker.setIcon(this.createVehicleIcon(vehicle));
        item.animId = null;
      }
    };

    item.animId = requestAnimationFrame(frame);
  }

  selectVehicle(vehicleId) {
    this.selectedVehicleId = vehicleId;
    const vehicle = this.vehicleData.get(vehicleId);
    if (!vehicle) return;

    this.map.panTo([vehicle.latitude, vehicle.longitude], { animate: true, duration: 0.5 });
    this.updateVehicleDrawer(vehicle);

    const drawer = document.getElementById('vehicleDetailDrawer');
    if (drawer) drawer.classList.remove('d-none');
  }

  updateVehicleDrawer(vehicle) {
    const isMoving = vehicle.status === 1 || vehicle.status === 'Moving';
    const isIdle = vehicle.status === 2 || vehicle.status === 'Idle';
    const statusText = isMoving ? 'Moving' : isIdle ? 'Idle' : 'Offline';
    const statusBadgeClass = isMoving ? 'bg-success' : isIdle ? 'bg-warning text-dark' : 'bg-secondary';

    const setEl = (id, val) => {
      const el = document.getElementById(id);
      if (el) el.innerText = val;
    };

    setEl('drawerVehicleNumber', vehicle.vehicleNumber);
    setEl('drawerVehicleName', vehicle.vehicleName || 'Fleet Vehicle');
    setEl('drawerDriverName', vehicle.driverName || 'Unassigned');
    setEl('drawerSpeed', `${Math.round(vehicle.speed || 0)} km/h`);
    setEl('drawerHeading', `${Math.round(vehicle.heading || 0)}°`);
    setEl('drawerFuel', `${Math.round(vehicle.currentFuelLevel || 0)} / ${Math.round(vehicle.fuelCapacity || 60)} L`);
    setEl('drawerLocation', `${Number(vehicle.latitude).toFixed(4)}, ${Number(vehicle.longitude).toFixed(4)}`);
    setEl('drawerLastUpdated', new Date(vehicle.timestamp).toLocaleTimeString());

    const badge = document.getElementById('drawerStatusBadge');
    if (badge) {
      badge.className = `badge ${statusBadgeClass} px-2 py-1`;
      badge.innerText = statusText;
    }

    const detailBtn = document.getElementById('drawerDetailsBtn');
    if (detailBtn) detailBtn.href = `/Vehicles/Details/${vehicle.vehicleId}`;

    const tripsBtn = document.getElementById('drawerTripsBtn');
    if (tripsBtn) tripsBtn.href = `/Trips?vehicleId=${vehicle.vehicleId}`;
  }

  fitAllVehicles() {
    if (this.markers.size === 0) return;
    const group = [];
    this.markers.forEach(item => group.push(item.marker.getLatLng()));
    if (group.length > 0) {
      this.map.fitBounds(L.latLngBounds(group), { padding: [50, 50] });
    }
  }

  filterByStatus(status) {
    this.statusFilter = status;
    this.markers.forEach((item, id) => {
      this.map.removeLayer(item.marker);
    });
    this.markers.clear();

    this.vehicleData.forEach(v => {
      this.upsertVehicleMarker(v, false);
    });
  }

  initSignalR() {
    if (typeof signalR === 'undefined') return;

    this.signalRConnection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/vehicleTracking')
      .withAutomaticReconnect([0, 2000, 5000, 10000])
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    this.signalRConnection.on('VehicleLocationUpdated', (telemetry) => {
      this.upsertVehicleMarker(telemetry, true);
    });

    this.signalRConnection.on('VehicleStatusChanged', (evt) => {
      console.log('Vehicle status changed:', evt);
    });

    this.signalRConnection.on('NewAlert', (alert) => {
      if (window.showToast) {
        window.showToast(alert.title, alert.description, alert.severity === 4 || alert.severity === 'Critical' ? 'error' : 'warning');
      }
    });

    this.signalRConnection.on('GeofenceEntered', (evt) => {
      if (window.showToast) {
        window.showToast(`Geofence Entered: ${evt.vehicleNumber}`, `Entered ${evt.geofenceName}`, 'info');
      }
    });

    this.signalRConnection.on('GeofenceExited', (evt) => {
      if (window.showToast) {
        window.showToast(`Geofence Exited: ${evt.vehicleNumber}`, `Left ${evt.geofenceName}`, 'warning');
      }
    });

    this.signalRConnection.start()
      .then(() => console.log('SignalR Telemetry connected successfully!'))
      .catch(err => console.error('SignalR Telemetry connection error:', err));
  }

  bindControls() {
    const fitBtn = document.getElementById('mapFitAllBtn');
    if (fitBtn) fitBtn.addEventListener('click', () => this.fitAllVehicles());

    const filterSelect = document.getElementById('mapStatusFilter');
    if (filterSelect) {
      filterSelect.addEventListener('change', (e) => this.filterByStatus(e.target.value));
    }

    const closeDrawerBtn = document.getElementById('closeDrawerBtn');
    if (closeDrawerBtn) {
      closeDrawerBtn.addEventListener('click', () => {
        const drawer = document.getElementById('vehicleDetailDrawer');
        if (drawer) drawer.classList.add('d-none');
        this.selectedVehicleId = null;
      });
    }

    const centerBtn = document.getElementById('drawerCenterBtn');
    if (centerBtn) {
      centerBtn.addEventListener('click', () => {
        if (this.selectedVehicleId && this.vehicleData.has(this.selectedVehicleId)) {
          const v = this.vehicleData.get(this.selectedVehicleId);
          this.map.setView([v.latitude, v.longitude], 14, { animate: true });
        }
      });
    }
  }
}

window.LiveTrackingMap = LiveTrackingMap;
