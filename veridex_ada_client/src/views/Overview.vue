<template>
  <div class="overview">
    <div class="container">
      <header class="header">
        <h1 class="title">Accessibility Auditing Platform</h1>
        <p class="subtitle">Scan websites for accessibility issues using real browser automation and axe-core</p>
      </header>

      <div class="stats-grid">
        <div class="stat-card">
          <div class="stat-value">{{ stats.totalScans }}</div>
          <div class="stat-label">Total Scans</div>
        </div>
        <div class="stat-card">
          <div class="stat-value">{{ stats.avgScore }}</div>
          <div class="stat-label">Average Score</div>
        </div>
        <div class="stat-card">
          <div class="stat-value">{{ stats.recentScans }}</div>
          <div class="stat-label">Recent Scans</div>
        </div>
      </div>

      <div class="actions">
        <router-link to="/audit" class="btn btn-primary">Start New Audit</router-link>
        <router-link to="/install" class="btn btn-secondary">Install Widget</router-link>
      </div>

      <div class="features">
        <h2 class="features-title">Features</h2>
        <div class="features-grid">
          <div class="feature">
            <div class="feature-icon">🔍</div>
            <h3 class="feature-title">Real Scanning</h3>
            <p class="feature-text">Playwright browser automation with axe-core accessibility testing</p>
          </div>
          <div class="feature">
            <div class="feature-icon">🛡️</div>
            <h3 class="feature-title">Security First</h3>
            <p class="feature-text">SSRF protection with private IP and localhost blocking</p>
          </div>
          <div class="feature">
            <div class="feature-icon">📊</div>
            <h3 class="feature-title">Detailed Reports</h3>
            <p class="feature-text">Comprehensive violation reports with WCAG references</p>
          </div>
          <div class="feature">
            <div class="feature-icon">♿</div>
            <h3 class="feature-title">Embeddable Widget</h3>
            <p class="feature-text">Add accessibility controls to any website with copy-paste snippet</p>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue';
import { getAllScans } from '../services/api';

const stats = ref({
  totalScans: 0,
  avgScore: 0,
  recentScans: 0
});

onMounted(async () => {
  try {
    const scans = await getAllScans(100);
    stats.value.totalScans = scans.length;
    stats.value.recentScans = scans.filter(s => {
      const created = new Date(s.createdAt);
      const dayAgo = new Date(Date.now() - 24 * 60 * 60 * 1000);
      return created > dayAgo;
    }).length;
    
    const completedScans = scans.filter(s => s.status === 'completed' && s.result);
    if (completedScans.length > 0) {
      const totalScore = completedScans.reduce((sum, s) => sum + (s.result?.score || 0), 0);
      stats.value.avgScore = Math.round(totalScore / completedScans.length);
    }
  } catch (error) {
    console.error('Failed to load stats:', error);
  }
});
</script>

<style scoped>
.overview {
  padding: 2rem 1rem;
}

.container {
  max-width: 1200px;
  margin: 0 auto;
}

.header {
  text-align: center;
  margin-bottom: 3rem;
}

.title {
  font-size: 2.5rem;
  font-weight: 700;
  color: var(--color-gray-900);
  margin-bottom: 0.5rem;
}

.subtitle {
  font-size: 1.125rem;
  color: var(--color-gray-600);
}

.stats-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 1.5rem;
  margin-bottom: 2rem;
}

.stat-card {
  background: white;
  border-radius: 0.5rem;
  border: 1px solid var(--color-gray-200);
  padding: 1.5rem;
  text-align: center;
}

.stat-value {
  font-size: 2.5rem;
  font-weight: 700;
  color: var(--color-primary);
  margin-bottom: 0.5rem;
}

.stat-label {
  font-size: 0.875rem;
  color: var(--color-gray-600);
  font-weight: 500;
}

.actions {
  display: flex;
  gap: 1rem;
  justify-content: center;
  margin-bottom: 3rem;
}

.features {
  margin-top: 3rem;
}

.features-title {
  font-size: 1.875rem;
  font-weight: 700;
  text-align: center;
  margin-bottom: 2rem;
}

.features-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
  gap: 2rem;
}

.feature {
  text-align: center;
}

.feature-icon {
  font-size: 3rem;
  margin-bottom: 1rem;
}

.feature-title {
  font-size: 1.25rem;
  font-weight: 600;
  margin-bottom: 0.5rem;
}

.feature-text {
  color: var(--color-gray-600);
  font-size: 0.875rem;
}
</style>
