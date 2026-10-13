<template>
  <div class="new-audit">
    <div class="container">
      <h1 class="title">New Accessibility Audit</h1>
      
      <form @submit.prevent="submitScan" class="form-card">
        <div class="form-group">
          <label for="url" class="label">Website URL</label>
          <input
            id="url"
            v-model="url"
            type="url"
            class="input"
            placeholder="https://example.com"
            required
            :disabled="loading"
          />
          <p class="help-text">Enter a public HTTP or HTTPS URL to scan</p>
        </div>

        <div v-if="error" class="error-message">
          {{ error }}
        </div>

        <div class="form-actions">
          <button type="submit" class="btn btn-primary" :disabled="loading">
            {{ loading ? 'Starting Scan...' : 'Start Scan' }}
          </button>
        </div>
      </form>

      <div class="info-card">
        <h2 class="info-title">What gets scanned?</h2>
        <ul class="info-list">
          <li>WCAG 2.1 Level A and AA guidelines</li>
          <li>Common accessibility issues (missing alt text, color contrast, keyboard navigation)</li>
          <li>HTML semantic structure</li>
          <li>ARIA attributes and roles</li>
          <li>Form labels and inputs</li>
        </ul>
        
        <h2 class="info-title">Security & Privacy</h2>
        <ul class="info-list">
          <li>Only public URLs are accepted (localhost and private IPs are blocked)</li>
          <li>Scans run in isolated browser contexts</li>
          <li>No personal data is collected from scanned websites</li>
          <li>Scan history is stored locally on the server</li>
        </ul>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue';
import { useRouter } from 'vue-router';
import { createScan } from '../services/api';

const router = useRouter();
const url = ref('');
const loading = ref(false);
const error = ref('');

async function submitScan() {
  if (!url.value) return;
  
  loading.value = true;
  error.value = '';
  
  try {
    const scan = await createScan({ url: url.value });
    router.push(`/scan/${scan.id}`);
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Failed to start scan';
  } finally {
    loading.value = false;
  }
}
</script>

<style scoped>
.new-audit {
  padding: 2rem 1rem;
}

.container {
  max-width: 800px;
  margin: 0 auto;
}

.title {
  font-size: 2rem;
  font-weight: 700;
  margin-bottom: 2rem;
  text-align: center;
}

.form-card {
  background: white;
  border-radius: 0.5rem;
  border: 1px solid var(--color-gray-200);
  padding: 2rem;
  margin-bottom: 2rem;
}

.form-group {
  margin-bottom: 1.5rem;
}

.label {
  display: block;
  font-weight: 500;
  margin-bottom: 0.5rem;
  color: var(--color-gray-700);
}

.help-text {
  margin-top: 0.5rem;
  font-size: 0.875rem;
  color: var(--color-gray-500);
}

.error-message {
  padding: 0.75rem;
  background: #fee2e2;
  color: #991b1b;
  border-radius: 0.375rem;
  margin-bottom: 1rem;
  font-size: 0.875rem;
}

.form-actions {
  display: flex;
  justify-content: flex-end;
}

.info-card {
  background: white;
  border-radius: 0.5rem;
  border: 1px solid var(--color-gray-200);
  padding: 2rem;
}

.info-title {
  font-size: 1.25rem;
  font-weight: 600;
  margin-bottom: 1rem;
  margin-top: 1.5rem;
}

.info-title:first-child {
  margin-top: 0;
}

.info-list {
  list-style-position: inside;
  color: var(--color-gray-600);
  font-size: 0.875rem;
}

.info-list li {
  margin-bottom: 0.5rem;
}
</style>
