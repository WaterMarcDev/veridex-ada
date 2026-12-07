<template>
  <div class="new-audit">
    <div class="container">
      <div class="page-header">
        <div class="eyebrow">AUTOMATED DIAGNOSTICS</div>
        <h1 class="title">New Accessibility Audit</h1>
        <p class="subtitle">Run headless Chromium browser automation with axe-core evaluation</p>
      </div>
      
      <form @submit.prevent="submitScan" class="form-card">
        <div class="form-group">
          <label for="url" class="label">Target Website URL</label>
          <div class="input-wrapper input-with-icon">
            <svg class="input-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <circle cx="12" cy="12" r="10" />
              <line x1="2" y1="12" x2="22" y2="12" />
              <path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z" />
            </svg>
            <input
              id="url"
              v-model="url"
              type="text"
              inputmode="url"
              autocomplete="url"
              spellcheck="false"
              class="input input-lg input-mono"
              placeholder="e.g. wikipedia.org, stripe.com, or yoursite.com"
              required
              :disabled="loading"
            />
          </div>
          <div class="sample-urls">
            <span class="sample-label">Quick Test:</span>
            <button type="button" class="sample-chip" @click="url = 'https://w3.org'" :disabled="loading">w3.org</button>
            <button type="button" class="sample-chip" @click="url = 'https://wikipedia.org'" :disabled="loading">wikipedia.org</button>
            <button type="button" class="sample-chip" @click="url = 'https://gov.uk'" :disabled="loading">gov.uk</button>
            <button type="button" class="sample-chip" @click="url = 'https://news.ycombinator.com'" :disabled="loading">news.ycombinator.com</button>
          </div>
        </div>

        <div class="form-group">
          <label class="label">Compliance Standard</label>
          <div class="standard-options">
            <button
              type="button"
              :class="['standard-card', { active: standard === 'wcag21aa' }]"
              @click="standard = 'wcag21aa'"
              :disabled="loading"
            >
              <div class="standard-title">WCAG 2.1 AA</div>
              <div class="standard-desc">Standard Global Baseline</div>
            </button>
            <button
              type="button"
              :class="['standard-card', { active: standard === 'wcag22aa' }]"
              @click="standard = 'wcag22aa'"
              :disabled="loading"
            >
              <div class="standard-title">WCAG 2.2 AA</div>
              <div class="standard-desc">Latest W3C Recommendation</div>
            </button>
            <button
              type="button"
              :class="['standard-card', { active: standard === 'section508' }]"
              @click="standard = 'section508'"
              :disabled="loading"
            >
              <div class="standard-title">Section 508</div>
              <div class="standard-desc">US Federal Government</div>
            </button>
            <button
              type="button"
              :class="['standard-card', { active: standard === 'all' }]"
              @click="standard = 'all'"
              :disabled="loading"
            >
              <div class="standard-title">Comprehensive</div>
              <div class="standard-desc">All Rules & Best Practices</div>
            </button>
          </div>
        </div>

        <div class="form-group">
          <label class="label">Audit Scope & Depth</label>
          <div class="depth-options">
            <button
              type="button"
              :class="['depth-card', { active: maxPages === 1 }]"
              @click="maxPages = 1"
              :disabled="loading"
            >
              <div class="depth-header">
                <span class="depth-title">Single Page</span>
                <span class="depth-tag">⚡ Fast (~2-4s)</span>
              </div>
              <div class="depth-desc">Audits the exact target URL specified above</div>
            </button>
            <button
              type="button"
              :class="['depth-card', { active: maxPages === 50 }]"
              @click="maxPages = 50"
              :disabled="loading"
            >
              <div class="depth-header">
                <span class="depth-title">Full Website</span>
                <span class="depth-tag">🌐 Up to 50 Pages</span>
              </div>
              <div class="depth-desc">Automatically crawls and audits all internal pages across the site</div>
            </button>
          </div>
        </div>

        <div v-if="error" class="error-message">
          <span class="error-icon">⚠️</span> {{ error }}
        </div>

        <div class="form-actions">
          <button type="submit" class="btn btn-primary btn-lg" :disabled="loading">
            <span v-if="loading" class="spinner-small"></span>
            {{ loading ? (maxPages > 1 ? 'Crawling Full Website...' : 'Auditing Target...') : (maxPages > 1 ? 'Start Full Website Audit' : 'Start Single Page Audit') }}
          </button>
        </div>
      </form>

      <div class="info-grid">
        <div class="info-card">
          <h2 class="info-title">
            <svg class="icon-accent-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <polyline points="20 6 9 17 4 12" />
            </svg>
            What Gets Evaluated?
          </h2>
          <ul class="info-list">
            <li>WCAG 2.1 Level A and AA standards coverage</li>
            <li>Color contrast ratios across normal and large text</li>
            <li>ARIA roles, attributes, landmarks, and tree hierarchy</li>
            <li>Form control labels, missing alt text, and interactive buttons</li>
            <li>Keyboard focusability and tabindex validity</li>
          </ul>
        </div>
        
        <div class="info-card">
          <h2 class="info-title">
            <svg class="icon-accent-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z" />
            </svg>
            Enterprise Security & Privacy
          </h2>
          <ul class="info-list">
            <li>SSRF defenses block localhost, private IPv4/IPv6, and metadata endpoints</li>
            <li>Audits execute in isolated disposable Chromium contexts</li>
            <li>Zero PII (Personally Identifiable Information) retention</li>
            <li>Audit reports are cryptographically stored on your host instance</li>
          </ul>
        </div>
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
const maxPages = ref(1);
const standard = ref('wcag21aa');
const loading = ref(false);
const error = ref('');

function normalizeUrl(raw: string): string {
  const trimmed = raw.trim();
  if (!trimmed) return trimmed;
  if (/^https?:\/\//i.test(trimmed)) {
    return trimmed;
  }
  return `https://${trimmed}`;
}

async function submitScan() {
  if (!url.value) return;
  
  const targetUrl = normalizeUrl(url.value);
  url.value = targetUrl;
  
  loading.value = true;
  error.value = '';
  
  try {
    const scan = await createScan({ 
      url: targetUrl, 
      maxPages: maxPages.value,
      standard: standard.value
    });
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
  padding: 3rem 1.5rem 5rem;
}

.container {
  max-width: 860px;
  margin: 0 auto;
}

.page-header {
  text-align: center;
  margin-bottom: 2.5rem;
}

.eyebrow {
  display: inline-block;
  font-size: 0.75rem;
  font-weight: 700;
  letter-spacing: 0.14em;
  color: var(--color-primary);
  margin-bottom: 0.5rem;
}

.title {
  font-size: 2.35rem;
  color: var(--color-text-title);
  margin-bottom: 0.5rem;
}

.subtitle {
  color: var(--color-text-body);
  font-size: 1rem;
}

.form-card {
  background: var(--color-bg-card);
  border-radius: 0.75rem;
  border: 1px solid var(--color-border);
  padding: 2.25rem;
  margin-bottom: 2rem;
}

.form-group {
  margin-bottom: 1.5rem;
}

.label {
  display: block;
  font-weight: 600;
  margin-bottom: 0.625rem;
  color: var(--color-text-title);
  font-size: 0.875rem;
  letter-spacing: 0.01em;
}

.input-lg {
  padding: 0.925rem 1.15rem;
  font-size: 0.98rem;
}

.help-text {
  margin-top: 0.75rem;
  font-size: 0.8125rem;
  color: var(--color-text-muted);
  line-height: 1.5;
}

.help-text code {
  color: var(--color-accent);
  background: rgba(212, 163, 89, 0.1);
  padding: 0.15rem 0.35rem;
  border-radius: 4px;
}

.sample-urls {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.5rem;
  margin-top: 0.85rem;
}

.sample-label {
  font-size: 0.78rem;
  color: var(--color-text-muted);
  font-weight: 600;
}

.sample-chip {
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  color: var(--color-text-body);
  font-family: var(--font-mono);
  padding: 0.25rem 0.65rem;
  border-radius: 9999px;
  font-size: 0.74rem;
  cursor: pointer;
  transition: all 0.2s ease;
}

.sample-chip:hover {
  background: rgba(212, 163, 89, 0.12);
  border-color: var(--color-accent);
  color: var(--color-text-white);
}

.standard-options {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 150px), 1fr));
  gap: 0.75rem;
}

.standard-card {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  text-align: left;
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  border-radius: 0.5rem;
  padding: 0.8rem 1rem;
  cursor: pointer;
  transition: all 0.2s cubic-bezier(0.16, 1, 0.3, 1);
  width: 100%;
}

.standard-card:hover:not(:disabled) {
  border-color: rgba(212, 163, 89, 0.45);
  background: var(--color-bg-card-hover);
  transform: translateY(-1px);
}

.standard-card.active {
  border-color: var(--color-primary);
  background: rgba(217, 93, 36, 0.1);
  box-shadow: 0 0 0 1px rgba(217, 93, 36, 0.5);
}

.standard-card:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.standard-title {
  font-size: 0.875rem;
  font-weight: 700;
  color: var(--color-text-white);
  margin-bottom: 0.25rem;
}

.standard-desc {
  font-size: 0.75rem;
  color: var(--color-text-muted);
  line-height: 1.3;
}

.depth-options {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 240px), 1fr));
  gap: 1rem;
}

.depth-card {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  text-align: left;
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  border-radius: 0.625rem;
  padding: 1rem 1.125rem;
  cursor: pointer;
  transition: all 0.2s cubic-bezier(0.16, 1, 0.3, 1);
  width: 100%;
}

.depth-card:hover:not(:disabled) {
  border-color: rgba(212, 163, 89, 0.45);
  background: var(--color-bg-card-hover);
  transform: translateY(-1px);
}

.depth-card.active {
  border-color: var(--color-primary);
  background: rgba(217, 93, 36, 0.1);
  box-shadow: 0 0 0 1px rgba(217, 93, 36, 0.5);
}

.depth-card:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.depth-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  width: 100%;
  margin-bottom: 0.375rem;
  flex-wrap: wrap;
  gap: 0.35rem;
}

.depth-title {
  font-size: 0.9375rem;
  font-weight: 700;
  color: var(--color-text-white);
  letter-spacing: -0.01em;
}

.depth-tag {
  font-size: 0.6875rem;
  font-weight: 700;
  padding: 0.2rem 0.5rem;
  border-radius: 9999px;
  background: var(--color-bg-surface-soft);
  color: var(--color-text-muted);
  border: 1px solid var(--color-border);
}

.depth-card.active .depth-tag {
  background: rgba(212, 163, 89, 0.14);
  color: var(--color-accent);
  border-color: rgba(212, 163, 89, 0.35);
}

.depth-desc {
  font-size: 0.75rem;
  color: var(--color-text-body);
  line-height: 1.4;
}

.error-message {
  padding: 0.875rem 1.125rem;
  background: var(--color-badge-error-bg);
  color: var(--color-badge-error-text);
  border: 1px solid var(--color-badge-error-border);
  border-radius: 0.375rem;
  margin-bottom: 1.25rem;
  font-size: 0.875rem;
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.form-actions {
  display: flex;
  justify-content: flex-end;
}

.btn-lg {
  padding: 0.75rem 1.75rem;
  font-size: 0.9375rem;
  border-radius: 6px;
}

.spinner-small {
  width: 14px;
  height: 14px;
  border: 2px solid rgba(255, 255, 255, 0.3);
  border-top-color: white;
  border-radius: 50%;
  animation: spin 0.8s linear infinite;
}

@keyframes spin {
  to { transform: rotate(360deg); }
}

.info-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 280px), 1fr));
  gap: 1.5rem;
}

.info-card {
  background: var(--color-bg-card);
  border-radius: 0.75rem;
  border: 1px solid var(--color-border-subtle);
  padding: 2rem;
}

.info-title {
  font-size: 1.125rem;
  font-weight: 700;
  color: var(--color-text-white);
  margin-bottom: 1rem;
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.icon-accent-svg {
  width: 20px;
  height: 20px;
  color: var(--color-primary);
  flex-shrink: 0;
}

.info-list {
  list-style: none;
  padding: 0;
}

.info-list li {
  position: relative;
  padding-left: 1.25rem;
  margin-bottom: 0.625rem;
  color: var(--color-text-body);
  font-size: 0.875rem;
  line-height: 1.5;
}

.info-list li::before {
  content: "•";
  position: absolute;
  left: 0;
  color: var(--color-primary);
  font-weight: bold;
}

@media (max-width: 640px) {
  .new-audit {
    padding: 2rem 1rem 4rem;
  }

  .title {
    font-size: 1.75rem;
  }

  .form-card, .info-card {
    padding: 1.25rem 1rem;
  }

  .form-actions {
    justify-content: stretch;
  }

  .form-actions .btn {
    width: 100%;
  }

  .sample-urls {
    gap: 0.35rem;
  }

  .standard-options {
    grid-template-columns: 1fr;
  }

  .depth-options {
    grid-template-columns: 1fr;
  }

  .info-grid {
    grid-template-columns: 1fr;
  }
}
</style>
