<template>
  <div v-if="progress" class="dl-progress-banner" role="status" aria-live="polite">
    <div class="dl-progress-header">
      <span class="dl-label">{{ label }}</span>
      <span class="dl-metrics">{{ statusText }}</span>
    </div>
    <div class="dl-track">
      <div
        v-if="progress.stage === 'generating' || progress.percent === null"
        class="dl-fill indeterminate"
      ></div>
      <div
        v-else
        class="dl-fill"
        :style="{ width: `${progress.percent}%` }"
      ></div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import type { DownloadProgress } from '../services/api';

const props = defineProps<{
  label: string;
  progress: DownloadProgress | null;
}>();

function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
}

const statusText = computed(() => {
  const p = props.progress;
  if (!p) return '';
  if (p.stage === 'generating') return 'Rendering document...';
  if (p.stage === 'complete') return `100% · ${formatBytes(p.loadedBytes)}`;
  if (p.percent !== null && p.totalBytes) {
    return `${p.percent}% · ${formatBytes(p.loadedBytes)} / ${formatBytes(p.totalBytes)}`;
  }
  return `Downloading · ${formatBytes(p.loadedBytes)}`;
});
</script>

<style scoped>
.dl-progress-banner {
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
  border-radius: 8px;
  padding: 0.85rem 1.1rem;
  margin-bottom: 1.25rem;
}

.dl-progress-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  margin-bottom: 0.55rem;
  flex-wrap: wrap;
}

.dl-label {
  font-size: 0.875rem;
  font-weight: 600;
  color: var(--color-text-title);
}

.dl-metrics {
  font-family: var(--font-mono);
  font-size: 0.8rem;
  color: var(--color-accent);
}

.dl-track {
  height: 6px;
  width: 100%;
  background: var(--color-bg-surface-hover);
  border-radius: 3px;
  overflow: hidden;
  position: relative;
}

.dl-fill {
  height: 100%;
  background: var(--color-primary);
  border-radius: 3px;
  transition: width 0.15s ease;
}

.dl-fill.indeterminate {
  width: 38%;
  position: absolute;
  animation: dl-slide 1.2s infinite ease-in-out;
}

@keyframes dl-slide {
  0% {
    left: -38%;
  }
  100% {
    left: 100%;
  }
}
</style>
