<template>
  <div class="history">
    <div class="container">
      <div class="header">
        <h1 class="title">Scan History</h1>
        <div class="actions">
          <button 
            v-if="scans.length > 0" 
            @click="confirmDeleteAll" 
            class="btn btn-danger"
            :disabled="loading"
          >
            Delete All
          </button>
          <router-link to="/audit" class="btn btn-primary">New Scan</router-link>
        </div>
      </div>

      <div v-if="loading" class="loading">Loading scan history...</div>
      
      <div v-else-if="error" class="error-message">
        {{ error }}
      </div>

      <div v-else-if="scans.length === 0" class="empty-state">
        <div class="empty-icon">📋</div>
        <h2>No scans yet</h2>
        <p>Start your first accessibility audit to see results here</p>
        <router-link to="/audit" class="btn btn-primary">Start First Scan</router-link>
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
                View Results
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
          
          <div v-if="scan.result" class="scan-score">
            <div :class="['score-badge', scoreClass(scan.result.score)]">
              {{ scan.result.score }}
            </div>
            <div class="score-details">
              <span class="detail-item error">
                {{ scan.result.violationCount }} violations
              </span>
              <span class="detail-item success">
                {{ scan.result.passCount }} passes
              </span>
            </div>
          </div>
          
          <div v-else-if="scan.error" class="scan-error">
            Error: {{ scan.error }}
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
  if (!confirm('Are you sure you want to delete ALL scans? This cannot be undone.')) return;
  
  loading.value = true;
  try {
    await deleteAllScans();
    scans.value = [];
  } catch (err) {
    alert('Failed to delete scans');
  } finally {
    loading.value = false;
  }
}

onMounted(loadScans);
</script>

<style scoped>
.history {
  padding: 2rem 1rem;
}

.container {
  max-width: 1200px;
  margin: 0 auto;
}

.header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 2rem;
}

.title {
  font-size: 2rem;
  font-weight: 700;
}

.actions {
  display: flex;
  gap: 1rem;
}

.btn-sm {
  padding: 0.5rem 1rem;
  font-size: 0.813rem;
}

.loading {
  text-align: center;
  padding: 3rem;
  color: var(--color-gray-600);
}

.error-message {
  background: #fee2e2;
  color: #991b1b;
  padding: 1rem;
  border-radius: 0.5rem;
  text-align: center;
}

.empty-state {
  background: white;
  border-radius: 0.5rem;
  border: 1px solid var(--color-gray-200);
  padding: 4rem 2rem;
  text-align: center;
}

.empty-icon {
  font-size: 4rem;
  margin-bottom: 1rem;
}

.empty-state h2 {
  font-size: 1.5rem;
  margin-bottom: 0.5rem;
}

.empty-state p {
  color: var(--color-gray-600);
  margin-bottom: 2rem;
}

.scans-list {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.scan-card {
  background: white;
  border-radius: 0.5rem;
  border: 1px solid var(--color-gray-200);
  padding: 1.5rem;
}

.scan-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: 1rem;
  margin-bottom: 1rem;
}

.scan-info {
  flex: 1;
  min-width: 0;
}

.scan-url {
  display: block;
  font-weight: 600;
  color: var(--color-gray-900);
  text-decoration: none;
  margin-bottom: 0.5rem;
  word-break: break-all;
}

.scan-url:hover {
  color: var(--color-primary);
}

.scan-meta {
  display: flex;
  gap: 1rem;
  align-items: center;
  font-size: 0.875rem;
}

.scan-date {
  color: var(--color-gray-600);
}

.scan-actions {
  display: flex;
  gap: 0.5rem;
  flex-shrink: 0;
}

.scan-score {
  display: flex;
  align-items: center;
  gap: 1.5rem;
}

.score-badge {
  width: 60px;
  height: 60px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 1.5rem;
  font-weight: 700;
  border: 3px solid;
}

.score-badge.score-excellent { border-color: var(--color-success); background: #d1fae5; color: #065f46; }
.score-badge.score-good { border-color: #10b981; background: #d1fae5; color: #065f46; }
.score-badge.score-fair { border-color: var(--color-warning); background: #fef3c7; color: #92400e; }
.score-badge.score-poor { border-color: var(--color-error); background: #fee2e2; color: #991b1b; }

.score-details {
  display: flex;
  gap: 1.5rem;
  font-size: 0.875rem;
}

.detail-item.error { color: var(--color-error); }
.detail-item.success { color: var(--color-success); }

.scan-error {
  color: var(--color-error);
  font-size: 0.875rem;
  padding: 0.75rem;
  background: #fee2e2;
  border-radius: 0.375rem;
}
</style>
