<template>
  <div class="history">
    <div class="container">
      <div class="header">
        <div>
          <div class="eyebrow">AUDIT LOG</div>
          <h1 class="title">Scan History</h1>
        </div>
        <div class="actions">
          <button 
            v-if="scans.length > 0" 
            @click="confirmDeleteAll" 
            class="btn btn-danger"
            :disabled="loading"
          >
            Delete All
          </button>
          <router-link to="/audit" class="btn btn-primary">New Audit</router-link>
        </div>
      </div>

      <div v-if="loading" class="status-card">
        <div class="spinner"></div>
        <p>Loading audit history...</p>
      </div>
      
      <div v-else-if="error" class="error-message">
        {{ error }}
      </div>

      <div v-else-if="scans.length === 0" class="empty-state">
        <div class="empty-icon">📋</div>
        <h2>No Audits Performed Yet</h2>
        <p>Run your first automated accessibility audit to track compliance and scores here</p>
        <router-link to="/audit" class="btn btn-primary">Start First Audit</router-link>
      </div>

      <div v-else class="scans-list">
        <div v-for="scan in scans" :key="scan.id" class="scan-card">
          <div class="scan-header">
            <div class="scan-info">
              <router-link :to="`/scan/${scan.id}`" class="scan-url">
                {{ scan.url }}
              </router-link>
              <div class="scan-meta">
                <span class="scan-date">{{ formatDate(scan.createdAt) }}</span>
                <span :class="['badge', statusBadgeClass(scan.status)]">
                  {{ scan.status }}
                </span>
              </div>
            </div>
            <div class="scan-actions">
              <router-link 
                v-if="scan.status === 'completed'" 
                :to="`/scan/${scan.id}`" 
                class="btn btn-secondary btn-sm"
              >
                View Report
              </router-link>
              <button 
                @click="confirmDelete(scan.id)" 
                class="btn btn-danger btn-sm"
                :disabled="deleting === scan.id"
              >
                {{ deleting === scan.id ? 'Deleting...' : 'Delete' }}
              </button>
            </div>
          </div>
          
          <div v-if="scan.result" class="scan-score-section">
            <div :class="['score-badge', scoreClass(scan.result.score)]">
              <span class="score-number">{{ scan.result.score }}</span>
              <span class="score-tag">SCORE</span>
            </div>
            <div class="score-details">
              <span class="detail-item error">
                <span class="dot error-dot"></span>
                <strong>{{ scan.result.violationCount }}</strong> violations
              </span>
              <span class="detail-item success">
                <span class="dot success-dot"></span>
                <strong>{{ scan.result.passCount }}</strong> passes
              </span>
              <span class="detail-item warning" v-if="scan.result.incompleteCount">
                <span class="dot warning-dot"></span>
                <strong>{{ scan.result.incompleteCount }}</strong> incomplete
              </span>
            </div>
          </div>
          
          <div v-else-if="scan.error" class="scan-error">
            Failed: {{ scan.error }}
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue';
import { getAllScans, deleteScan, deleteAllScans } from '../services/api';
import type { ScanResponse } from '../types/scan';

const scans = ref<ScanResponse[]>([]);
const loading = ref(true);
const error = ref('');
const deleting = ref('');

function statusBadgeClass(status: string) {
  switch (status) {
    case 'completed': return 'badge-success';
    case 'failed': return 'badge-error';
    case 'scanning': return 'badge-warning';
    default: return 'badge-info';
  }
}

function scoreClass(score: number) {
  if (score >= 90) return 'score-excellent';
  if (score >= 70) return 'score-good';
  if (score >= 50) return 'score-fair';
  return 'score-poor';
}

function formatDate(dateString: string) {
  const date = new Date(dateString);
  return new Intl.DateTimeFormat('en-US', {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  }).format(date);
}

async function loadScans() {
  loading.value = true;
  error.value = '';
  try {
    scans.value = await getAllScans();
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Failed to load scans';
  } finally {
    loading.value = false;
  }
}

async function confirmDelete(id: string) {
  if (!confirm('Are you sure you want to delete this scan?')) return;
  
  deleting.value = id;
  try {
    await deleteScan(id);
    scans.value = scans.value.filter(s => s.id !== id);
  } catch (err) {
    alert('Failed to delete scan');
  } finally {
    deleting.value = '';
  }
}

async function confirmDeleteAll() {
  if (!confirm('Are you sure you want to delete all scans? This action cannot be undone.')) return;
  
  loading.value = true;
  try {
    await deleteAllScans();
    scans.value = [];
  } catch (err) {
    alert('Failed to delete all scans');
  } finally {
    loading.value = false;
  }
}

onMounted(() => {
  loadScans();
});
</script>

<style scoped>
.history {
  padding: 3rem 1.5rem 5rem;
}

.container {
  max-width: 1080px;
  margin: 0 auto;
}

.header {
  display: flex;
  justify-content: space-between;
  align-items: flex-end;
  margin-bottom: 2.5rem;
}

.eyebrow {
  font-size: 0.75rem;
  font-weight: 700;
  letter-spacing: 0.14em;
  color: var(--color-primary);
  margin-bottom: 0.25rem;
}

.title {
  font-size: 2.25rem;
  font-weight: 800;
  color: #ffffff;
  letter-spacing: -0.02em;
}

.actions {
  display: flex;
  gap: 1rem;
}

.btn-sm {
  padding: 0.4rem 0.875rem;
  font-size: 0.8125rem;
}

.status-card {
  background: var(--color-bg-card);
  border: 1px solid var(--color-border-subtle);
  border-radius: 0.75rem;
  padding: 3rem;
  text-align: center;
  color: #94a3b8;
}

.spinner {
  width: 36px;
  height: 36px;
  border: 3px solid rgba(255, 106, 0, 0.2);
  border-top-color: var(--color-primary);
  border-radius: 50%;
  animation: spin 0.8s linear infinite;
  margin: 0 auto 1rem;
}

@keyframes spin {
  to { transform: rotate(360deg); }
}

.error-message {
  padding: 1rem;
  background: rgba(239, 68, 68, 0.15);
  color: #f87171;
  border: 1px solid rgba(239, 68, 68, 0.3);
  border-radius: 0.5rem;
}

.empty-state {
  text-align: center;
  padding: 4rem 2rem;
  background: var(--color-bg-card);
  border: 1px solid var(--color-border-subtle);
  border-radius: 0.75rem;
}

.empty-icon {
  font-size: 3rem;
  margin-bottom: 1rem;
}

.empty-state h2 {
  color: #ffffff;
  margin-bottom: 0.5rem;
  font-size: 1.5rem;
}

.empty-state p {
  color: #94a3b8;
  margin-bottom: 1.5rem;
}

.scans-list {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
}

.scan-card {
  background: var(--color-bg-card);
  border: 1px solid var(--color-border-subtle);
  border-radius: 0.75rem;
  padding: 1.75rem;
  transition: all 0.2s ease;
}

.scan-card:hover {
  border-color: rgba(255, 106, 0, 0.3);
}

.scan-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  margin-bottom: 1.25rem;
  gap: 1rem;
}

.scan-info {
  flex: 1;
}

.scan-url {
  font-size: 1.15rem;
  font-weight: 700;
  color: #ffffff;
  text-decoration: none;
  display: block;
  margin-bottom: 0.5rem;
  word-break: break-all;
  transition: color 0.2s;
}

.scan-url:hover {
  color: var(--color-primary);
}

.scan-meta {
  display: flex;
  align-items: center;
  gap: 1rem;
  font-size: 0.8125rem;
}

.scan-date {
  color: #64748b;
}

.scan-actions {
  display: flex;
  gap: 0.75rem;
  align-items: center;
}

.scan-score-section {
  display: flex;
  align-items: center;
  gap: 1.5rem;
  padding-top: 1.25rem;
  border-top: 1px solid var(--color-border-subtle);
}

.score-badge {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  width: 58px;
  height: 58px;
  border-radius: 0.5rem;
  border: 2px solid;
  font-weight: 800;
}

.score-number {
  font-size: 1.25rem;
  line-height: 1;
}

.score-tag {
  font-size: 0.55rem;
  letter-spacing: 0.08em;
  opacity: 0.8;
  margin-top: 2px;
}

.score-excellent {
  border-color: #10b981;
  background: rgba(16, 185, 129, 0.15);
  color: #34d399;
}

.score-good {
  border-color: #10b981;
  background: rgba(16, 185, 129, 0.15);
  color: #34d399;
}

.score-fair {
  border-color: #f59e0b;
  background: rgba(245, 158, 11, 0.15);
  color: #fbbf24;
}

.score-poor {
  border-color: #ef4444;
  background: rgba(239, 68, 68, 0.15);
  color: #f87171;
}

.score-details {
  display: flex;
  gap: 1.5rem;
  font-size: 0.875rem;
}

.detail-item {
  display: flex;
  align-items: center;
  gap: 0.4rem;
}

.dot {
  width: 8px;
  height: 8px;
  border-radius: 50%;
}

.error-dot { background: #ef4444; }
.success-dot { background: #10b981; }
.warning-dot { background: #f59e0b; }

.detail-item.error { color: #f87171; }
.detail-item.success { color: #34d399; }
.detail-item.warning { color: #fbbf24; }

.scan-error {
  color: #f87171;
  font-size: 0.875rem;
  padding-top: 1rem;
  border-top: 1px solid var(--color-border-subtle);
}

@media (max-width: 640px) {
  .header {
    flex-direction: column;
    align-items: flex-start;
    gap: 1rem;
  }
  .scan-header {
    flex-direction: column;
  }
}
</style>
