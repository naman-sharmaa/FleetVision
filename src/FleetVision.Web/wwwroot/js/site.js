/**
 * FleetVision Frontend Core Script
 */

// Theme Management
(function () {
  const THEME_KEY = 'fleetvision_theme';
  const savedTheme = localStorage.getItem(THEME_KEY) || 'dark';
  document.documentElement.setAttribute('data-theme', savedTheme);
  document.documentElement.setAttribute('data-bs-theme', savedTheme);

  window.toggleTheme = function () {
    const current = document.documentElement.getAttribute('data-theme') || 'dark';
    const next = current === 'dark' ? 'light' : 'dark';
    document.documentElement.setAttribute('data-theme', next);
    document.documentElement.setAttribute('data-bs-theme', next);
    localStorage.setItem(THEME_KEY, next);
    updateThemeIcon(next);
    window.dispatchEvent(new CustomEvent('themeChanged', { detail: { theme: next } }));
  };

  function updateThemeIcon(theme) {
    const icon = document.getElementById('themeToggleIcon');
    if (icon) {
      icon.className = theme === 'dark' ? 'bi bi-sun-fill text-warning' : 'bi bi-moon-stars-fill text-primary';
    }
  }

  document.addEventListener('DOMContentLoaded', () => {
    updateThemeIcon(savedTheme);
  });
})();

// Sidebar, Search, and Live Notifications
document.addEventListener('DOMContentLoaded', () => {
  const toggleBtn = document.getElementById('sidebarToggleBtn');
  const sidebar = document.getElementById('appSidebar');

  if (toggleBtn && sidebar) {
    toggleBtn.addEventListener('click', () => {
      sidebar.classList.toggle('show');
    });
  }

  // Global quick vehicle search
  const searchInput = document.getElementById('globalSearchInput');
  if (searchInput) {
    searchInput.addEventListener('keydown', (e) => {
      if (e.key === 'Enter') {
        e.preventDefault();
        const q = searchInput.value.trim();
        if (q) {
          window.location.href = `/Vehicles?search=${encodeURIComponent(q)}`;
        }
      }
    });
  }

  // Auto-dismiss alerts
  setTimeout(() => {
    const alerts = document.querySelectorAll('.alert-dismissible');
    alerts.forEach(alert => {
      const bsAlert = bootstrap.Alert.getInstance(alert) || new bootstrap.Alert(alert);
      bsAlert.close();
    });
  }, 5000);

  // Load real active alerts in navbar
  window.refreshTopbarNotifications();
});

window.refreshTopbarNotifications = async function () {
  const badge = document.getElementById('unreadNotifCount');
  const listEl = document.getElementById('topbarNotifList');
  if (!badge || !listEl) return;

  try {
    const res = await fetch('/api/alerts/active');
    if (!res.ok) return;
    const data = await res.json();
    const count = data.count || 0;
    const alerts = data.alerts || [];

    if (count > 0) {
      badge.innerText = count > 99 ? '99+' : count;
      badge.classList.remove('d-none');
    } else {
      badge.classList.add('d-none');
    }

    if (alerts.length === 0) {
      listEl.innerHTML = '<div class="p-4 text-center text-muted small"><i class="bi bi-check-circle text-success fs-4 d-block mb-1"></i>All clear — no active alerts.</div>';
      return;
    }

    listEl.innerHTML = alerts.slice(0, 5).map(a => {
      const isCrit = a.severity === 4 || a.severity === 'Critical';
      const isHigh = a.severity === 3 || a.severity === 'High';
      const iconCls = isCrit ? 'bi-exclamation-octagon-fill text-danger' : isHigh ? 'bi-exclamation-triangle-fill text-warning' : 'bi-info-circle-fill text-info';
      return `
        <a href="/Alerts" class="list-group-item list-group-item-action py-2 text-decoration-none">
          <div class="d-flex align-items-start gap-2">
            <i class="bi ${iconCls} fs-6 mt-1"></i>
            <div class="flex-grow-1 overflow-hidden">
              <div class="fw-semibold small text-truncate">${escapeHtml(a.title)}</div>
              <div class="text-muted text-truncate" style="font-size: 0.75rem;">${escapeHtml(a.vehicleNumber || '')} • ${escapeHtml(a.description || '')}</div>
            </div>
          </div>
        </a>`;
    }).join('');
  } catch (err) {
    console.warn('Could not refresh notifications:', err);
  }
};

window.acknowledgeAllAlerts = async function () {
  try {
    const res = await fetch('/api/alerts/acknowledge-all', { method: 'PUT' });
    if (res.ok) {
      await window.refreshTopbarNotifications();
      const kpi = document.getElementById('kpiActiveAlerts');
      if (kpi) kpi.innerText = '0';
      if (window.showToast) window.showToast('Alerts Cleared', 'All active alerts marked as acknowledged.', 'success');
    }
  } catch (err) {
    console.error(err);
  }
};

function escapeHtml(str) {
  return String(str)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

// Toast Notification Helper (rate-limited for calm UX)
window.showToast = function (title, message, type = 'info') {
  if (typeof Swal !== 'undefined') {
    const Toast = Swal.mixin({
      toast: true,
      position: 'top-end',
      showConfirmButton: false,
      timer: 3000,
      timerProgressBar: true
    });

    Toast.fire({
      icon: type,
      title: title,
      text: message
    });
  } else {
    console.log(`[${type.toUpperCase()}] ${title}: ${message}`);
  }
};
