<template>
  <div class="scan-results">
    <div class="container">
      <div v-if="loading" class="loading">Loading scan results...</div>
      
      <div v-else-if="error" class="error-card">
        <h2>Error Loading Scan</h2>
        <p>{{ error }}</p>
        <router-link to="/audit" class="btn btn-primary">Start New Scan</router-link>
      </div>

      <div v-else-if="scan">
        <div class="header">
          <div>
            <h1 class="title">Accessibility Audit Results</h1>
            <p class="url">{{ scan.url }}</p>
          </div>
          <span :class="['badge', statusBadgeClass]">{{ scan.status }}</span>
        </div>

        <div v-if="scan.status === 'pending' || scan.status === 'scanning'" class="status-card">
          <div class="spinner"></div>
          <p>{{ scan.status === 'pending' ? 'Scan queued...' : 'Scanning website...' }}</p>
        </div>

        <div v-else-if="scan.status === 'failed'" class="error-card">
          <h2>Scan Failed</h2>
          <p>{{ scan.error || 'Unknown error occurred' }}</p>
        </div>

        <div v-else-if="scan.result" class="results">
          <div class="score-card">
            <div class="score-circle" :class="scoreClass">
              <div class="score-value">{{ scan.result.score }}</div>
              <div class="score-label">Score</div>
            </div>
            <div class="score-info">
              <p class="score-description">{{ scoreDescription }}</p>
              <p class="score-disclaimer">
                This score is a heuristic indicator, not an official WCAG/ADA compliance certificate.
                Manual testing with assistive technologies is required for full validation.
              </p>
            </div>
          </div>

          <div class="stats-grid">
            <div class="stat-item">
              <div class="stat-value error">{{ scan.result.violationCount }}</div>
              <div class="stat-label">Violations</div>
            </div>
            <div class="stat-item">
              <div class="stat-value success">{{ scan.result.passCount }}</div>
              <div class="stat-label">Passes</div>
            </div>
            <div class="stat-item">
              <div class="stat-value warning">{{ scan.result.incompleteCount }}</div>
              <div class="stat-label">Incomplete</div>
            </div>
          </div>

          <div class="violations-section">
            <div class="section-header">
              <h2 class="section-title">Violations ({{ filteredViolations.length }})</h2>
              <div class="filters">
                <select v-model="impactFilter" class="filter-select">
                  <option value="">All Impacts</option>
                  <option value="critical">Critical</option>
                  <option value="serious">Serious</option>
                  <option value="moderate">Moderate</option>
                  <option value="minor">Minor</option>
                </select>
              </div>
            </div>

            <div v-if="filteredViolations.length === 0" class="empty-state">
              No violations found with selected filters
            </div>

            <div v-for="violation in filteredViolations" :key="violation.id" class="violation-card">
              <div class="violation-header">
                <span :class="['impact-badge', `impact-${violation.impact}`]">
                  {{ violation.impact }}
                </span>
                <h3 class="violation-title">{{ violation.help }}</h3>
              </div>
              <p class="violation-description">{{ violation.description }}</p>
              <div class="violation-meta">
                <span class="node-count">{{ violation.nodes.length }} affected element(s)</span>
                <a :href="violation.helpUrl" target="_blank" rel="noopener" class="help-link">
                  Learn more →
                </a>
              </div>
              <div class="tags">
                <span v-for="tag in violation.tags" :key="tag" class="tag">{{ tag }}</span>
              </div>
            </div>
          </div>

          <div class="metadata-section">
            <h2 class="section-title">Scan Metadata</h2>
            <dl class="metadata-list">
              <dt>Page Title:</dt>
              <dd>{{ scan.result.metadata.title }}</dd>
              <dt>Scanned URL:</dt>
              <dd>{{ scan.result.metadata.url }}</dd>
              <dt>Scan Duration:</dt>
              <dd>{{ scan.result.scanDurationSeconds }}s</dd>
              <dt>Scoring Version:</dt>
              <dd>{{ scan.result.scoringVersion }}</dd>
            </dl>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted } from 'vue';
import { useRoute } from 'vue-router';
import { getScan } from '../services/api';
import type { ScanResponse } from '../types/scan';

const route = useRoute();
const scan = ref<ScanResponse | null>(null);
const loading = ref(true);
const error = ref('');
const impactFilter = ref('');
let pollInterval: number | null = null;

const statusBadgeClass = computed(() => {
  if (!scan.value) return 'badge-info';
  switch (scan.value.status) {
    case 'completed': return 'badge-success';
    case 'failed': return 'badge-error';
    case 'scanning': return 'badge-warning';
    default: return 'badge-info';
  }
});

const scoreClass = computed(() => {
  if (!scan.value?.result) return '';
  const score = scan.value.result.score;
  if (score >= 90) return 'score-excellent';
  if (score >= 70) return 'score-good';
  if (score >= 50) return 'score-fair';
  return 'score-poor';
});

const scoreDescription = computed(() => {
  if (!scan.value?.result) return '';
  const score = scan.value.result.score;
  if (score >= 90) return 'Excellent accessibility with minimal issues';
  if (score >= 70) return 'Good accessibility with some improvements needed';
  if (score >= 50) return 'Fair accessibility with significant issues to address';
  return 'Poor accessibility requiring immediate attention';
});

const filteredViolations = computed(() => {
  if (!scan.value?.result?.violations) return [];
  if (!impactFilter.value) return scan.value.result.violations;
  return scan.value.result.violations.filter(v => v.impact === impactFilter.value);
});

async function loadScan() {
  try {
    const id = route.params.id as string;
    scan.value = await getScan(id);
    
    if (scan.value.status === 'pending' || scan.value.status === 'scanning') {
      startPolling();
    }
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Failed to load scan';
  } finally {
    loading.value = false;
  }
}

function startPolling() {
  if (pollInterval) return;
  pollInterval = window.setInterval(async () => {
    try {
      const id = route.params.id as string;
      const updated = await getScan(id);
      scan.value = updated;
      
      if (updated.status !== 'pending' && updated.status !== 'scanning') {
        stopPolling();
      }
    } catch (err) {
      console.error('Polling error:', err);
      stopPolling();
    }
  }, 2000);
}

function stopPolling() {
  if (pollInterval) {
    clearInterval(pollInterval);
    pollInterval = null;
  }
}

onMounted(loadScan);
onUnmounted(stopPolling);
</script>

<style scoped>
.scan-results {
  padding: 2rem 1rem;
}

.container {
  max-width: 1200px;
  margin: 0 auto;
}

.loading {
  text-align: center;
  padding: 3rem;
  color: var(--color-gray-600);
}

.header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  margin-bottom: 2rem;
}

.title {
  font-size: 2rem;
  font-weight: 700;
  margin-bottom: 0.5rem;
}

.url {
  color: var(--color-gray-600);
  font-size: 0.875rem;
  word-break: break-all;
}

.status-card {
  background: white;
  border-radius: 0.5rem;
  border: 1px solid var(--color-gray-200);
  padding: 3rem;
  text-align: center;
}

.spinner {
  border: 3px solid var(--color-gray-200);
  border-top-color: var(--color-primary);
  border-radius: 50%;
  width: 40px;
  height: 40px;
  animation: spin 1s linear infinite;
  margin: 0 auto 1rem;
}

@keyframes spin {
  to { transform: rotate(360deg); }
}

.error-card {
  background: white;
  border-radius: 0.5rem;
  border: 1px solid var(--color-error);
  padding: 2rem;
  text-align: center;
}

.error-card h2 {
  color: var(--color-error);
  margin-bottom: 1rem;
}

.score-card {
  background: white;
  border-radius: 0.5rem;
  border: 1px solid var(--color-gray-200);
  padding: 2rem;
  display: flex;
  gap: 2rem;
  align-items: center;
  margin-bottom: 2rem;
}

.score-circle {
  flex-shrink: 0;
  width: 120px;
  height: 120px;
  border-radius: 50%;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  border: 4px solid;
}

.score-excellent { border-color: var(--color-success); background: #d1fae5; }
.score-good { border-color: #10b981; background: #d1fae5; }
.score-fair { border-color: var(--color-warning); background: #fef3c7; }
.score-poor { border-color: var(--color-error); background: #fee2e2; }

.score-value {
  font-size: 2.5rem;
  font-weight: 700;
}

.score-label {
  font-size: 0.875rem;
  color: var(--color-gray-600);
}

.score-info {
  flex: 1;
}

.score-description {
  font-size: 1.125rem;
  font-weight: 600;
  margin-bottom: 0.5rem;
}

.score-disclaimer {
  font-size: 0.875rem;
  color: var(--color-gray-600);
  line-height: 1.5;
}

.stats-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(150px, 1fr));
  gap: 1rem;
  margin-bottom: 2rem;
}

.stat-item {
  background: white;
  border-radius: 0.5rem;
  border: 1px solid var(--color-gray-200);
  padding: 1.5rem;
  text-align: center;
}

.stat-value {
  font-size: 2rem;
  font-weight: 700;
  margin-bottom: 0.5rem;
}

.stat-value.error { color: var(--color-error); }
.stat-value.success { color: var(--color-success); }
.stat-value.warning { color: var(--color-warning); }

.stat-label {
  font-size: 0.875rem;
  color: var(--color-gray-600);
}

.violations-section, .metadata-section {
  background: white;
  border-radius: 0.5rem;
  border: 1px solid var(--color-gray-200);
  padding: 2rem;
  margin-bottom: 2rem;
}

.section-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1.5rem;
}

.section-title {
  font-size: 1.5rem;
  font-weight: 600;
}

.filter-select {
  padding: 0.5rem 0.75rem;
  border: 1px solid var(--color-gray-300);
  border-radius: 0.375rem;
  font-size: 0.875rem;
}

.empty-state {
  text-align: center;
  padding: 2rem;
  color: var(--color-gray-500);
}

.violation-card {
  border: 1px solid var(--color-gray-200);
  border-radius: 0.375rem;
  padding: 1.5rem;
  margin-bottom: 1rem;
}

.violation-header {
  display: flex;
  align-items: center;
  gap: 1rem;
  margin-bottom: 0.75rem;
}

.impact-badge {
  padding: 0.25rem 0.75rem;
  border-radius: 9999px;
  font-size: 0.75rem;
  font-weight: 600;
  text-transform: uppercase;
}

.impact-critical { background: #fee2e2; color: #991b1b; }
.impact-serious { background: #fed7aa; color: #9a3412; }
.impact-moderate { background: #fef3c7; color: #92400e; }
.impact-minor { background: #dbeafe; color: #1e40af; }

.violation-title {
  font-size: 1.125rem;
  font-weight: 600;
}

.violation-description {
  color: var(--color-gray-600);
  font-size: 0.875rem;
  margin-bottom: 1rem;
}

.violation-meta {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.75rem;
  font-size: 0.875rem;
}

.node-count {
  color: var(--color-gray-600);
}

.help-link {
  color: var(--color-primary);
  text-decoration: none;
}

.help-link:hover {
  text-decoration: underline;
}

.tags {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
}

.tag {
  padding: 0.25rem 0.5rem;
  background: var(--color-gray-100);
  border-radius: 0.25rem;
  font-size: 0.75rem;
  color: var(--color-gray-700);
}

.metadata-list {
  display: grid;
  grid-template-columns: auto 1fr;
  gap: 0.75rem 1.5rem;
  font-size: 0.875rem;
}

.metadata-list dt {
  font-weight: 600;
  color: var(--color-gray-700);
}

.metadata-list dd {
  color: var(--color-gray-600);
  word-break: break-all;
}
</style>
