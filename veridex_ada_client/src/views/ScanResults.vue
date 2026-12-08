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
          <div class="header-right">
            <span v-if="scan.ciMetadata" class="badge badge-warning">
              {{ scan.ciMetadata.source || 'CI' }}<template v-if="scan.ciMetadata.prNumber"> · PR #{{ scan.ciMetadata.prNumber }}</template>
            </span>
            <span v-if="standardLabel" class="badge badge-standard">{{ standardLabel }}</span>
            <button 
              v-if="scan.status === 'completed' && scan.result" 
              class="btn btn-secondary btn-download-csv"
              :disabled="downloadingCsv"
              @click="downloadCsv"
            >
              <span v-if="downloadingCsv" class="spinner-small"></span>
              <svg v-else class="pdf-btn-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path>
                <polyline points="14 2 14 8 20 8"></polyline>
                <line x1="16" y1="13" x2="8" y2="13"></line>
                <line x1="16" y1="17" x2="8" y2="17"></line>
              </svg>
              <span>{{ downloadingCsv ? 'Exporting...' : 'Download CSV' }}</span>
            </button>
            <button 
              v-if="scan.status === 'completed' && scan.result" 
              class="btn btn-primary btn-download-pdf"
              :disabled="downloadingPdf"
              @click="downloadPdf"
            >
              <span v-if="downloadingPdf" class="spinner-small"></span>
              <svg v-else class="pdf-btn-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" />
                <polyline points="7 10 12 15 17 10" />
                <line x1="12" y1="15" x2="12" y2="3" />
              </svg>
              <span>{{ downloadingPdf ? 'Generating PDF...' : 'Download PDF Report' }}</span>
            </button>
            <span :class="['badge', statusBadgeClass]">{{ scan.status }}</span>
          </div>
        </div>

        <DownloadProgressBar
          v-if="downloadProgress"
          :label="downloadLabel"
          :progress="downloadProgress"
        />

        <div v-if="scan.status === 'pending' || scan.status === 'scanning'" class="status-card scan-progress-card">
          <div class="scan-progress-top">
            <div class="scan-progress-heading">
              <div class="spinner spinner-inline"></div>
              <div>
                <div class="scan-progress-stage">{{ scanStageLabel }}</div>
                <p class="scan-progress-msg">{{ scanProgressMessage }}</p>
              </div>
            </div>
            <div class="scan-progress-stats">
              <span class="scan-progress-pct">{{ displayScanPercent }}%</span>
              <span class="scan-elapsed">{{ elapsedSeconds }}s elapsed</span>
            </div>
          </div>

          <div class="scan-progress-track" role="progressbar" :aria-valuenow="displayScanPercent" aria-valuemin="0" aria-valuemax="100">
            <div class="scan-progress-fill" :style="{ width: `${displayScanPercent}%` }"></div>
          </div>

          <div class="scan-progress-meta">
            <span v-if="scan.progress && scan.progress.maxPages > 1" class="scan-meta-pill">
              Pages: {{ scan.progress.pagesCompleted }} / {{ Math.max(1, scan.progress.pagesDiscovered) }} (limit {{ scan.progress.maxPages }})
            </span>
            <span v-if="scan.progress?.currentUrl" class="scan-meta-url" :title="scan.progress.currentUrl">
              {{ scan.progress.currentUrl }}
            </span>
            <span v-if="pollWarning" class="scan-poll-warn">{{ pollWarning }}</span>
          </div>
        </div>

        <div v-else-if="scan.status === 'failed'" class="error-card">
          <h2>Scan Failed</h2>
          <p>{{ scan.error || 'Unknown error occurred' }}</p>
        </div>

        <div v-else-if="scan.result" class="results">
          <div v-if="scan.result.authWallDetected" class="auth-wall-banner" role="status">
            <div class="auth-wall-body">
              <div class="auth-wall-title">Authentication Wall Detected — Protected Pages Skipped</div>
              <p class="auth-wall-text">
                {{ scan.result.authWallReason || 'One or more protected pages redirected to a login screen and were deduplicated to avoid skewed accessibility metrics.' }}
              </p>
              <div v-if="(scan.result.redirectedToLoginCount ?? 0) > 0 || (scan.result.skippedDuplicatePagesCount ?? 0) > 0" class="auth-wall-counts">
                <span v-if="scan.result.redirectedToLoginCount">Redirected routes: {{ scan.result.redirectedToLoginCount }}</span>
                <span v-if="scan.result.skippedDuplicatePagesCount">Duplicate login audits skipped: {{ scan.result.skippedDuplicatePagesCount }}</span>
              </div>
            </div>
            <router-link :to="reAuditWithAuthLocation" class="btn btn-primary auth-wall-cta">
              Enter Test Credentials &amp; Re-Scan
            </router-link>
          </div>

          <div class="score-card">
            <div class="score-circle" :class="scoreClass">
              <div class="score-value">{{ scan.result.score }}</div>
              <div class="score-label">{{ isMultiPage ? 'Avg Score' : 'Score' }}</div>
            </div>
            <div class="score-info">
              <div v-if="isMultiPage || scan.result.authenticatedModeUsed" class="scope-indicator">
                <span v-if="isMultiPage" class="scope-pill">Site-Wide Crawl</span>
                <span v-if="isMultiPage" class="scope-count">{{ scan.result.scannedPages?.length }} Pages Audited</span>
                <span v-if="scan.result.authenticatedModeUsed" class="auth-mode-pill">
                  Authenticated ({{ scan.result.authenticatedModeUsed }})
                </span>
              </div>
              <p class="score-description">{{ scoreDescription }}</p>
              <p class="score-disclaimer">
                {{ isMultiPage 
                  ? 'Score represents the aggregate weighted average across all crawled internal pages.' 
                  : 'This score is a heuristic indicator, not an official WCAG/ADA compliance certificate.' 
                }}
                Manual testing with assistive technologies is required for full validation.
              </p>
            </div>
          </div>

          <div class="stats-grid">
            <div class="stat-item">
              <div class="stat-value error">{{ scan.result.violationCount }}</div>
              <div class="stat-label">Total Violations</div>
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

          <!-- Multi-Page Crawl Breakdown Section -->
          <div v-if="isMultiPage && scan.result.scannedPages" class="scanned-pages-section">
            <div class="section-header">
              <div>
                <h2 class="section-title">Scanned Pages Breakdown</h2>
                <p class="section-subtitle">Accessibility health and score for each crawled page route</p>
              </div>
              <span class="pages-badge">{{ scan.result.scannedPages.length }} Pages Analyzed</span>
            </div>

            <div class="pages-table-wrapper">
              <table class="pages-table">
                <thead>
                  <tr>
                    <th>Page Route & Title</th>
                    <th class="text-center">Score</th>
                    <th class="text-center">Violations</th>
                    <th class="text-center">Passes</th>
                    <th class="text-right">Audit Time</th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="page in scan.result.scannedPages" :key="page.url">
                    <td>
                      <div class="page-name">{{ page.title || 'Untitled Page' }}</div>
                      <a :href="page.url" target="_blank" rel="noopener" class="page-link">{{ page.url }}</a>
                    </td>
                    <td class="text-center">
                      <span :class="['page-score-pill', getScoreClass(page.score)]">
                        {{ page.score }}
                      </span>
                    </td>
                    <td class="text-center">
                      <span class="count-pill pill-error">{{ page.violationCount }}</span>
                    </td>
                    <td class="text-center">
                      <span class="count-pill pill-success">{{ page.passCount }}</span>
                    </td>
                    <td class="text-right text-muted">
                      {{ page.scanDurationSeconds.toFixed(1) }}s
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>

          <div class="violations-section">
            <div class="section-header">
              <h2 class="section-title">Violations ({{ filteredViolations.length }})</h2>
              <div class="filters">
                <select v-model="impactFilter" class="input select-input filter-select">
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
              
              <div v-if="violation.nodes && violation.nodes.length" class="nodes-container">
                <details class="nodes-details">
                  <summary class="nodes-summary">
                    <span>Inspect {{ violation.nodes.length }} target selector(s)</span>
                  </summary>
                  <div class="nodes-list">
                    <div v-for="(node, nIdx) in violation.nodes" :key="nIdx" class="node-item">
                      <div class="node-target-row">
                        <code class="node-target">{{ Array.isArray(node.target) ? node.target.join(' ') : node.target }}</code>
                      </div>
                      <p v-if="node.failureSummary" class="node-failure">{{ node.failureSummary }}</p>
                    </div>
                  </div>
                </details>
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
              <template v-if="scan.ciMetadata">
                <dt>CI Source:</dt>
                <dd>{{ scan.ciMetadata.source || 'ci' }}<template v-if="scan.ciMetadata.ciKeyName"> (Key: {{ scan.ciMetadata.ciKeyName }})</template></dd>
                <dt v-if="scan.ciMetadata.repository">Repository:</dt>
                <dd v-if="scan.ciMetadata.repository">{{ scan.ciMetadata.repository }}</dd>
                <dt v-if="scan.ciMetadata.branch">Branch / PR:</dt>
                <dd v-if="scan.ciMetadata.branch">
                  {{ scan.ciMetadata.branch }}<template v-if="scan.ciMetadata.prNumber"> · PR #{{ scan.ciMetadata.prNumber }}</template>
                </dd>
                <dt v-if="scan.ciMetadata.commitSha">Commit SHA:</dt>
                <dd v-if="scan.ciMetadata.commitSha" style="font-family: var(--font-mono);">{{ scan.ciMetadata.commitSha }}</dd>
              </template>
            </dl>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, watch, onMounted, onUnmounted } from 'vue';
import { useRoute } from 'vue-router';
import DownloadProgressBar from '../components/DownloadProgressBar.vue';
import {
  getScan,
  getScanPdfUrl,
  getScanCsvUrl,
  downloadReportWithProgress,
  type DownloadProgress,
} from '../services/api';
import type { ScanResponse } from '../types/scan';

const route = useRoute();
const scan = ref<ScanResponse | null>(null);
const loading = ref(true);
const error = ref('');
const impactFilter = ref('');
const downloadingPdf = ref(false);
const downloadingCsv = ref(false);
const downloadProgress = ref<DownloadProgress | null>(null);
const downloadLabel = ref('');
const pollWarning = ref('');
const elapsedSeconds = ref(0);
let pollTimer: number | null = null;
let elapsedTimer: number | null = null;
let consecutivePollErrors = 0;

async function downloadCsv() {
  if (!scan.value) return;
  downloadingCsv.value = true;
  downloadLabel.value = 'Exporting CSV Report';
  try {
    await downloadReportWithProgress(
      getScanCsvUrl(scan.value.id),
      `veridex-ada-report-${scan.value.id.slice(0, 8)}.csv`,
      'csv',
      (p) => {
        downloadProgress.value = p;
      }
    );
  } catch (err: any) {
    alert(`Could not download CSV report: ${err.message || err}`);
  } finally {
    downloadingCsv.value = false;
    setTimeout(() => {
      if (!downloadingPdf.value && !downloadingCsv.value) {
        downloadProgress.value = null;
      }
    }, 1500);
  }
}

const standardLabel = computed(() => {
  const std = scan.value?.result?.standard?.toLowerCase();
  if (std === 'wcag2aa') return 'WCAG 2.0 AA';
  if (std === 'wcag21aa') return 'WCAG 2.1 AA';
  if (std === 'wcag22aa') return 'WCAG 2.2 AA';
  if (std === 'section508') return 'Section 508';
  if (std === 'all') return 'Comprehensive';
  return null;
});

async function downloadPdf() {
  if (!scan.value) return;
  downloadingPdf.value = true;
  downloadLabel.value = 'Generating PDF Audit Report';
  try {
    await downloadReportWithProgress(
      getScanPdfUrl(scan.value.id),
      `veridex-ada-report-${scan.value.id.slice(0, 8)}.pdf`,
      'pdf',
      (p) => {
        downloadProgress.value = p;
      }
    );
  } catch (err: any) {
    alert(`Could not download PDF report: ${err.message || err}`);
  } finally {
    downloadingPdf.value = false;
    setTimeout(() => {
      if (!downloadingPdf.value && !downloadingCsv.value) {
        downloadProgress.value = null;
      }
    }, 1500);
  }
}

const isMultiPage = computed(() => {
  return (scan.value?.result?.scannedPages?.length ?? 0) > 1;
});

const reAuditWithAuthLocation = computed(() => ({
  path: '/audit',
  query: {
    url: scan.value?.url || '',
    maxPages: (scan.value?.result?.scannedPages?.length ?? 1) > 1 ? '50' : '1',
    standard: scan.value?.result?.standard || 'wcag21aa',
    openAuth: '1'
  }
}));

function getScoreClass(score: number): string {
  if (score >= 90) return 'score-excellent';
  if (score >= 70) return 'score-good';
  if (score >= 50) return 'score-fair';
  return 'score-poor';
}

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

const displayScanPercent = computed(() => {
  if (scan.value?.progress) {
    return Math.min(99, Math.max(2, scan.value.progress.percent));
  }
  return scan.value?.status === 'pending' ? 5 : 15;
});

const scanStageLabel = computed(() => {
  const stage = scan.value?.progress?.stage;
  switch (stage) {
    case 'queued': return 'Queued';
    case 'initializing': return 'Initializing Browser';
    case 'sitemap': return 'Site Discovery';
    case 'auditing': return 'Auditing Accessibility';
    case 'aggregating': return 'Compiling Report';
    default: return scan.value?.status === 'pending' ? 'Queued' : 'Scanning Website';
  }
});

const scanProgressMessage = computed(() => {
  if (scan.value?.progress?.message) return scan.value.progress.message;
  return scan.value?.status === 'pending'
    ? 'Audit queued in scanning engine...'
    : 'Evaluating WCAG heuristics with headless Chromium & axe-core...';
});

function startElapsedTicker() {
  stopElapsedTicker();
  elapsedSeconds.value = scan.value?.createdAt
    ? Math.max(0, Math.floor((Date.now() - new Date(scan.value.createdAt).getTime()) / 1000))
    : 0;
  elapsedTimer = window.setInterval(() => {
    elapsedSeconds.value += 1;
  }, 1000);
}

function stopElapsedTicker() {
  if (elapsedTimer) {
    clearInterval(elapsedTimer);
    elapsedTimer = null;
  }
}

async function loadScan() {
  loading.value = true;
  error.value = '';
  pollWarning.value = '';
  stopPolling();
  try {
    const id = route.params.id as string;
    scan.value = await getScan(id);
    
    if (scan.value.status === 'pending' || scan.value.status === 'scanning') {
      startElapsedTicker();
      startPolling();
    } else {
      stopElapsedTicker();
    }
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Failed to load scan';
  } finally {
    loading.value = false;
  }
}

function scheduleNextPoll() {
  pollTimer = window.setTimeout(async () => {
    try {
      const id = route.params.id as string;
      const updated = await getScan(id);
      consecutivePollErrors = 0;
      pollWarning.value = '';
      scan.value = updated;
      
      if (updated.status !== 'pending' && updated.status !== 'scanning') {
        stopPolling();
        stopElapsedTicker();
        return;
      }
      scheduleNextPoll();
    } catch (err) {
      consecutivePollErrors += 1;
      console.error('Polling error:', err);
      if (consecutivePollErrors >= 6) {
        pollWarning.value = 'Connection interrupted. Retrying...';
      }
      if (consecutivePollErrors >= 15) {
        stopPolling();
        stopElapsedTicker();
        error.value = err instanceof Error ? err.message : 'Lost connection while polling scan status';
        return;
      }
      pollTimer = window.setTimeout(() => scheduleNextPoll(), 2000);
    }
  }, 1000);
}

function startPolling() {
  if (pollTimer) return;
  consecutivePollErrors = 0;
  scheduleNextPoll();
}

function stopPolling() {
  if (pollTimer) {
    clearTimeout(pollTimer);
    pollTimer = null;
  }
  stopElapsedTicker();
}

watch(() => route.params.id, (newId, oldId) => {
  if (newId && newId !== oldId) {
    loadScan();
  }
});

onMounted(loadScan);
onUnmounted(stopPolling);
</script>

<style scoped>
.scan-results {
  padding: 3rem 1.5rem 5rem;
}

.container {
  max-width: 1180px;
  margin: 0 auto;
}

.loading {
  text-align: center;
  padding: 4rem;
  color: var(--color-text-body);
  background: var(--color-bg-card);
  border-radius: 0.75rem;
  border: 1px solid var(--color-border);
}

.header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  margin-bottom: 2rem;
  gap: 1.5rem;
}

.header-right {
  display: flex;
  align-items: center;
  gap: 1rem;
  flex-wrap: wrap;
}

.btn-download-pdf {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.55rem 1.15rem;
  font-size: 0.875rem;
  font-weight: 600;
  text-decoration: none;
  border-radius: 6px;
  box-shadow: 0 2px 10px rgba(255, 85, 0, 0.25);
  transition: all 0.2s ease;
}

.btn-download-csv {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.55rem 1.15rem;
  font-size: 0.875rem;
  font-weight: 600;
  text-decoration: none;
  border-radius: 6px;
  background: var(--color-bg-surface-soft);
  border: 1px solid var(--color-border);
  color: var(--color-text-title);
  transition: all 0.2s ease;
}

.btn-download-csv:hover:not(:disabled) {
  background: var(--color-bg-surface-hover);
  border-color: var(--color-border-strong);
  transform: translateY(-1px);
}

.badge-standard {
  background: var(--color-badge-info-bg);
  border: 1px solid var(--color-badge-info-border);
  color: var(--color-badge-info-text);
  font-size: 0.75rem;
  font-weight: 700;
  letter-spacing: 0.05em;
  padding: 0.35rem 0.75rem;
  border-radius: 9999px;
  text-transform: uppercase;
}

.btn-download-pdf:hover {
  transform: translateY(-1px);
  box-shadow: 0 4px 16px rgba(255, 85, 0, 0.4);
}

.pdf-btn-icon {
  width: 16px;
  height: 16px;
  flex-shrink: 0;
}

.title {
  font-size: 2.25rem;
  font-weight: 800;
  color: var(--color-text-white);
  letter-spacing: -0.02em;
  margin-bottom: 0.35rem;
}

.url {
  color: var(--color-primary);
  font-size: 0.9375rem;
  word-break: break-all;
  font-weight: 500;
}

.scan-progress-card {
  padding: 2rem 2.25rem;
  text-align: left;
  border: 1px solid rgba(212, 163, 89, 0.25);
}

.scan-progress-top {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  margin-bottom: 1.15rem;
  flex-wrap: wrap;
}

.scan-progress-heading {
  display: flex;
  align-items: center;
  gap: 0.9rem;
}

.spinner-inline {
  width: 28px;
  height: 28px;
  margin: 0;
  flex-shrink: 0;
  border-width: 2.5px;
  border-color: rgba(198, 78, 39, 0.22);
  border-top-color: var(--color-primary);
}

.scan-progress-stage {
  font-size: 0.72rem;
  font-weight: 700;
  letter-spacing: 0.14em;
  text-transform: uppercase;
  color: var(--color-accent);
  margin-bottom: 0.2rem;
}

.scan-progress-msg {
  color: var(--color-text-white);
  font-size: 0.95rem;
  font-weight: 500;
}

.scan-progress-stats {
  display: flex;
  align-items: baseline;
  gap: 0.75rem;
}

.scan-progress-pct {
  font-family: var(--font-mono);
  font-size: 1.35rem;
  font-weight: 600;
  color: var(--color-text-white);
}

.scan-elapsed {
  font-family: var(--font-mono);
  font-size: 0.78rem;
  color: var(--color-text-muted);
}

.scan-progress-track {
  height: 8px;
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  border-radius: 9999px;
  overflow: hidden;
}

.scan-progress-fill {
  height: 100%;
  background: linear-gradient(90deg, var(--color-primary), var(--color-accent));
  border-radius: 9999px;
  transition: width 0.35s ease;
}

.scan-progress-meta {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.65rem 1rem;
  margin-top: 0.95rem;
  font-size: 0.8rem;
}

.scan-meta-pill {
  font-family: var(--font-mono);
  background: rgba(212, 163, 89, 0.1);
  color: var(--color-accent);
  border: 1px solid rgba(212, 163, 89, 0.28);
  border-radius: 9999px;
  padding: 0.2rem 0.65rem;
  font-size: 0.75rem;
}

.scan-meta-url {
  font-family: var(--font-mono);
  color: var(--color-text-muted);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  max-width: 100%;
}

.scan-poll-warn {
  color: var(--color-accent);
  font-size: 0.78rem;
}

.spinner {
  border: 3px solid rgba(255, 106, 0, 0.2);
  border-top-color: var(--color-primary);
  border-radius: 50%;
  width: 44px;
  height: 44px;
  animation: spin 0.8s linear infinite;
  margin: 0 auto 1.25rem;
}

@keyframes spin {
  to { transform: rotate(360deg); }
}

.error-card {
  background: var(--color-bg-card);
  border-radius: 0.75rem;
  border: 1px solid rgba(239, 68, 68, 0.4);
  padding: 2.5rem;
  text-align: center;
}

.error-card h2 {
  color: var(--color-error);
  margin-bottom: 1rem;
}

.error-card p {
  color: var(--color-text-body);
  margin-bottom: 1.5rem;
}

.score-card {
  background: var(--color-bg-card);
  border-radius: 0.75rem;
  border: 1px solid var(--color-border);
  padding: 2.25rem;
  display: flex;
  gap: 2.5rem;
  align-items: center;
  margin-bottom: 2rem;
  box-shadow: var(--color-shadow-card);
}

.score-circle {
  flex-shrink: 0;
  width: 128px;
  height: 128px;
  border-radius: 50%;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  border: 4px solid;
  box-shadow: var(--color-shadow-card);
}

.score-excellent {
  border-color: var(--color-success);
  background: var(--color-badge-success-bg);
  color: var(--color-badge-success-text);
}

.score-good {
  border-color: var(--color-success);
  background: var(--color-badge-success-bg);
  color: var(--color-badge-success-text);
}

.score-fair {
  border-color: var(--color-warning);
  background: var(--color-badge-warning-bg);
  color: var(--color-badge-warning-text);
}

.score-poor {
  border-color: var(--color-error);
  background: var(--color-badge-error-bg);
  color: var(--color-badge-error-text);
}

.score-value {
  font-size: 2.75rem;
  font-weight: 800;
  line-height: 1;
}

.score-label {
  font-size: 0.75rem;
  letter-spacing: 0.08em;
  opacity: 0.8;
  margin-top: 4px;
}

.score-info {
  flex: 1;
}

.score-description {
  font-size: 1.25rem;
  font-weight: 700;
  color: var(--color-text-white);
  margin-bottom: 0.5rem;
}

.score-disclaimer {
  font-size: 0.875rem;
  color: var(--color-text-body);
  line-height: 1.6;
}

.scope-indicator {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  margin-bottom: 0.5rem;
}

.scope-pill {
  font-size: 0.6875rem;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.05em;
  background: var(--color-primary-glow);
  color: var(--color-primary);
  border: 1px solid rgba(198, 78, 39, 0.35);
  padding: 0.2rem 0.55rem;
  border-radius: 9999px;
}

.scope-count {
  font-size: 0.75rem;
  color: var(--color-text-body);
  font-weight: 600;
}

.scanned-pages-section {
  background: var(--color-bg-card);
  border-radius: 0.75rem;
  border: 1px solid var(--color-border);
  padding: 2.25rem;
  margin-bottom: 2rem;
  box-shadow: var(--color-shadow-card);
}

.section-subtitle {
  font-size: 0.875rem;
  color: var(--color-text-body);
  margin-top: 0.25rem;
}

.pages-badge {
  font-size: 0.75rem;
  font-weight: 600;
  color: var(--color-text-title);
  background: var(--color-bg-surface-soft);
  border: 1px solid var(--color-border);
  padding: 0.35rem 0.75rem;
  border-radius: 9999px;
}

.pages-table-wrapper {
  overflow-x: auto;
  margin-top: 1.25rem;
  border: 1px solid var(--color-border);
  border-radius: 0.5rem;
  -webkit-overflow-scrolling: touch;
}

.pages-table {
  width: 100%;
  min-width: 620px;
  border-collapse: collapse;
  text-align: left;
  font-size: 0.875rem;
}

.pages-table th {
  background: var(--color-bg-elevated);
  color: var(--color-text-title);
  font-weight: 600;
  padding: 0.875rem 1.25rem;
  border-bottom: 1px solid var(--color-border);
}

.pages-table td {
  padding: 1rem 1.25rem;
  border-bottom: 1px solid var(--color-border-subtle);
  vertical-align: middle;
}

.pages-table tr:last-child td {
  border-bottom: none;
}

.pages-table tr:hover td {
  background: var(--color-bg-surface-soft);
}

.page-name {
  font-weight: 600;
  color: var(--color-text-white);
  margin-bottom: 0.2rem;
}

.page-link {
  font-size: 0.75rem;
  color: var(--color-primary);
  text-decoration: none;
  word-break: break-all;
}

.page-link:hover {
  text-decoration: underline;
}

.text-center { text-align: center; }
.text-right { text-align: right; }
.text-muted { color: var(--color-text-muted); font-size: 0.8125rem; }

.page-score-pill {
  display: inline-block;
  font-weight: 800;
  font-size: 0.875rem;
  padding: 0.25rem 0.625rem;
  border-radius: 0.375rem;
  border: 1px solid;
}

.count-pill {
  display: inline-block;
  font-weight: 700;
  font-size: 0.8125rem;
  padding: 0.2rem 0.55rem;
  border-radius: 9999px;
}

.pill-error {
  background: var(--color-badge-error-bg);
  color: var(--color-badge-error-text);
  border: 1px solid var(--color-badge-error-border);
}

.pill-success {
  background: var(--color-badge-success-bg);
  color: var(--color-badge-success-text);
  border: 1px solid var(--color-badge-success-border);
}

.nodes-container {
  margin: 0.875rem 0 1rem;
}

.nodes-details {
  background: var(--color-bg-elevated);
  border: 1px solid var(--color-border);
  border-radius: 0.375rem;
  overflow: hidden;
}

.nodes-summary {
  padding: 0.625rem 0.875rem;
  cursor: pointer;
  font-size: 0.8125rem;
  font-weight: 600;
  color: var(--color-text-title);
  user-select: none;
  transition: background 0.15s;
}

.nodes-summary:hover {
  background: var(--color-bg-surface-hover);
  color: var(--color-text-white);
}

.nodes-list {
  padding: 0.75rem 0.875rem;
  border-top: 1px solid var(--color-border-subtle);
  display: flex;
  flex-direction: column;
  gap: 0.625rem;
}

.node-item {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.node-target-row {
  display: flex;
  align-items: center;
}

.node-target {
  font-family: var(--font-mono);
  font-size: 0.75rem;
  background: var(--color-bg-code);
  color: var(--color-primary);
  padding: 0.35rem 0.6rem;
  border-radius: 0.25rem;
  border: 1px solid rgba(198, 78, 39, 0.25);
  word-break: break-all;
  overflow-wrap: anywhere;
  white-space: pre-wrap;
  max-width: 100%;
}

.node-failure {
  font-size: 0.75rem;
  color: var(--color-text-body);
  margin: 0.125rem 0 0;
  line-height: 1.4;
}

.stats-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
  gap: 1.25rem;
  margin-bottom: 2rem;
}

.stat-item {
  background: var(--color-bg-card);
  border-radius: 0.75rem;
  border: 1px solid var(--color-border);
  padding: 1.75rem;
  text-align: center;
  box-shadow: var(--color-shadow-card);
}

.stat-value {
  font-size: 2.25rem;
  font-weight: 800;
  margin-bottom: 0.35rem;
}

.stat-value.error { color: var(--color-error); }
.stat-value.success { color: var(--color-success); }
.stat-value.warning { color: var(--color-warning); }

.stat-label {
  font-size: 0.875rem;
  color: var(--color-text-body);
  font-weight: 500;
}

.violations-section, .metadata-section {
  background: var(--color-bg-card);
  border-radius: 0.75rem;
  border: 1px solid var(--color-border);
  padding: 2.25rem;
  margin-bottom: 2rem;
  box-shadow: var(--color-shadow-card);
}

.section-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1.75rem;
}

.section-title {
  font-size: 1.35rem;
  font-weight: 700;
  color: var(--color-text-white);
}

.filter-select {
  width: auto;
  min-width: 170px;
  padding: 0.55rem 2.5rem 0.55rem 0.9rem;
  font-size: 0.875rem;
}

.empty-state {
  text-align: center;
  padding: 3rem;
  color: var(--color-text-muted);
}

.violation-card {
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  border-radius: 0.5rem;
  padding: 1.75rem;
  margin-bottom: 1.25rem;
  transition: border-color 0.2s;
}

.violation-card:hover {
  border-color: rgba(198, 78, 39, 0.35);
}

.violation-header {
  display: flex;
  align-items: center;
  gap: 0.75rem 1rem;
  margin-bottom: 0.75rem;
  flex-wrap: wrap;
}

.impact-badge {
  padding: 0.25rem 0.75rem;
  border-radius: 9999px;
  font-size: 0.75rem;
  font-weight: 700;
  letter-spacing: 0.05em;
  text-transform: uppercase;
}

.impact-critical { background: var(--color-badge-error-bg); color: var(--color-badge-error-text); border: 1px solid var(--color-badge-error-border); }
.impact-serious { background: rgba(198, 78, 39, 0.12); color: var(--color-primary); border: 1px solid rgba(198, 78, 39, 0.3); }
.impact-moderate { background: var(--color-badge-warning-bg); color: var(--color-badge-warning-text); border: 1px solid var(--color-badge-warning-border); }
.impact-minor { background: var(--color-badge-info-bg); color: var(--color-badge-info-text); border: 1px solid var(--color-badge-info-border); }

.violation-title {
  font-size: 1.125rem;
  font-weight: 700;
  color: var(--color-text-white);
}

.violation-description {
  color: var(--color-text-body);
  font-size: 0.875rem;
  line-height: 1.6;
  margin-bottom: 1rem;
}

.violation-meta {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
  font-size: 0.875rem;
}

.node-count {
  color: var(--color-text-muted);
  font-weight: 500;
}

.help-link {
  color: var(--color-primary);
  text-decoration: none;
  font-weight: 600;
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
  padding: 0.25rem 0.625rem;
  background: var(--color-primary-glow);
  color: var(--color-accent);
  border: 1px solid rgba(198, 78, 39, 0.22);
  border-radius: 0.25rem;
  font-size: 0.75rem;
  font-weight: 500;
}

.metadata-list {
  display: grid;
  grid-template-columns: auto 1fr;
  gap: 0.875rem 2rem;
  font-size: 0.875rem;
}

.metadata-list dt {
  font-weight: 600;
  color: var(--color-text-title);
}

.metadata-list dd {
  color: var(--color-text-body);
  word-break: break-all;
}

@media (max-width: 768px) {
  .scan-results {
    padding: 2rem 1rem 4rem;
  }
  .title {
    font-size: 1.75rem;
  }
  .header {
    flex-direction: column;
    align-items: flex-start;
    gap: 1rem;
  }
  .header-right {
    width: 100%;
    gap: 0.5rem;
  }
  .btn-download-pdf,
  .btn-download-csv {
    flex: 1 1 auto;
    justify-content: center;
    text-align: center;
  }
  .score-card {
    flex-direction: column;
    text-align: center;
    padding: 1.5rem 1rem;
    gap: 1.5rem;
  }
  .section-header {
    flex-direction: column;
    align-items: flex-start;
    gap: 0.75rem;
  }
  .section-header .filters {
    width: 100%;
  }
  .filter-select {
    width: 100%;
  }
  .metadata-list {
    grid-template-columns: 1fr;
    gap: 0.4rem;
  }
  .metadata-list dt {
    margin-top: 0.5rem;
  }
  .metadata-section,
  .violations-section,
  .scanned-pages-section {
    padding: 1.25rem 1rem;
  }
  .violation-card {
    padding: 1.25rem 1rem;
  }
}

.auth-wall-banner {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 1rem 1.25rem;
  padding: 1.1rem 1.25rem;
  margin-bottom: 1.5rem;
  border-radius: 0.75rem;
  background: rgba(217, 119, 6, 0.11);
  border: 1px solid rgba(217, 119, 6, 0.4);
  border-left: 4px solid #d97706;
}

.auth-wall-body {
  flex: 1 1 320px;
}

.auth-wall-title {
  font-size: 0.98rem;
  font-weight: 700;
  color: var(--color-text-white);
  margin-bottom: 0.25rem;
}

.auth-wall-text {
  margin: 0;
  font-size: 0.875rem;
  line-height: 1.5;
  color: var(--color-text-body);
}

.auth-wall-counts {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem 1.25rem;
  margin-top: 0.45rem;
  font-size: 0.78rem;
  font-family: var(--font-mono);
  color: var(--color-text-muted);
}

.auth-wall-cta {
  white-space: nowrap;
}

.auth-mode-pill {
  font-size: 0.74rem;
  font-weight: 700;
  letter-spacing: 0.04em;
  text-transform: uppercase;
  padding: 0.2rem 0.6rem;
  border-radius: 9999px;
  background: rgba(16, 185, 129, 0.14);
  border: 1px solid rgba(16, 185, 129, 0.38);
  color: var(--color-text-white);
}
</style>
