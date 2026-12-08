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

        <div class="form-group auth-panel">
          <button
            type="button"
            class="auth-toggle"
            @click="showAuthPanel = !showAuthPanel"
            :disabled="loading"
            :aria-expanded="showAuthPanel"
          >
            <div class="auth-toggle-left">
              <span class="auth-toggle-title">Authentication (Optional — For Login-Protected Sites)</span>
              <span class="auth-toggle-sub">
                {{ authMode === 'none' ? 'Public pages only — expand if protected routes redirect to login' : `Enabled: ${authModeLabel}` }}
              </span>
            </div>
            <span class="auth-toggle-caret">{{ showAuthPanel ? '▲ Hide' : '▼ Configure' }}</span>
          </button>

          <div v-if="showAuthPanel" class="auth-body">
            <p class="auth-security-note">
              Ephemeral session only: credentials and tokens are used strictly in memory for this Chromium scan and are never saved to scan history, logs, or reports.
            </p>

            <div class="auth-mode-tabs">
              <button
                type="button"
                v-for="opt in authModeOptions"
                :key="opt.value"
                :class="['auth-mode-btn', { active: authMode === opt.value }]"
                @click="authMode = opt.value"
                :disabled="loading"
              >
                {{ opt.label }}
              </button>
            </div>

            <div v-if="authMode === 'form'" class="auth-fields">
              <div class="auth-field-row">
                <div class="auth-field">
                  <label for="auth-login-url" class="sub-label">Login Page URL (optional)</label>
                  <input
                    id="auth-login-url"
                    v-model="loginUrl"
                    type="text"
                    class="input input-mono"
                    placeholder="Defaults to target URL if it redirects to login"
                    :disabled="loading"
                  />
                </div>
              </div>
              <div class="auth-field-grid">
                <div class="auth-field">
                  <label for="auth-username" class="sub-label">Test Account Email / Username</label>
                  <input
                    id="auth-username"
                    v-model="authUsername"
                    type="text"
                    autocomplete="off"
                    class="input"
                    placeholder="qa-audit@company.com"
                    required
                    :disabled="loading"
                  />
                </div>
                <div class="auth-field">
                  <label for="auth-password" class="sub-label">Test Account Password</label>
                  <input
                    id="auth-password"
                    v-model="authPassword"
                    type="password"
                    autocomplete="off"
                    class="input"
                    placeholder="••••••••"
                    required
                    :disabled="loading"
                  />
                </div>
              </div>

              <details class="auth-advanced">
                <summary>Optional custom CSS selectors (only if auto-detection misses fields)</summary>
                <div class="auth-field-grid auth-advanced-grid">
                  <div class="auth-field">
                    <label for="auth-user-sel" class="sub-label">Username Selector</label>
                    <input id="auth-user-sel" v-model="usernameSelector" type="text" class="input input-mono" placeholder="e.g. #email" :disabled="loading" />
                  </div>
                  <div class="auth-field">
                    <label for="auth-pass-sel" class="sub-label">Password Selector</label>
                    <input id="auth-pass-sel" v-model="passwordSelector" type="text" class="input input-mono" placeholder="e.g. #password" :disabled="loading" />
                  </div>
                  <div class="auth-field">
                    <label for="auth-submit-sel" class="sub-label">Submit Selector</label>
                    <input id="auth-submit-sel" v-model="submitSelector" type="text" class="input input-mono" placeholder="e.g. button[type=submit]" :disabled="loading" />
                  </div>
                </div>
              </details>
            </div>

            <div v-else-if="authMode === 'bearer'" class="auth-fields">
              <label for="auth-bearer" class="sub-label">Bearer Token (sent only to target origin)</label>
              <input
                id="auth-bearer"
                v-model="bearerToken"
                type="password"
                autocomplete="off"
                class="input input-mono"
                placeholder="eyJhbGciOi... (with or without 'Bearer ' prefix)"
                required
                :disabled="loading"
              />
            </div>

            <div v-else-if="authMode === 'cookie'" class="auth-fields">
              <label for="auth-cookie" class="sub-label">Session Cookie Header (scoped to target host)</label>
              <input
                id="auth-cookie"
                v-model="cookieHeader"
                type="password"
                autocomplete="off"
                class="input input-mono"
                placeholder="session_id=abc123; csrf_token=xyz"
                required
                :disabled="loading"
              />
            </div>

            <div v-else-if="authMode === 'storageState'" class="auth-fields">
              <label for="auth-storage" class="sub-label">Playwright storageState JSON</label>
              <textarea
                id="auth-storage"
                v-model="storageStateJson"
                rows="4"
                class="input input-mono auth-textarea"
                placeholder='{"cookies": [...], "origins": [...]}'
                required
                :disabled="loading"
              ></textarea>
            </div>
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
import { computed, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { createScan } from '../services/api';
import type { ScanAuthConfig } from '../types/scan';

type AuthMode = 'none' | 'form' | 'bearer' | 'cookie' | 'storageState';

const route = useRoute();
const router = useRouter();
const url = ref(typeof route.query.url === 'string' ? route.query.url : '');
const initialMaxPages = Number(route.query.maxPages);
const maxPages = ref(initialMaxPages === 50 ? 50 : 1);
const queryStandard = typeof route.query.standard === 'string' ? route.query.standard : '';
const standard = ref(
  ['wcag21aa', 'wcag22aa', 'section508', 'all'].includes(queryStandard)
    ? queryStandard
    : 'wcag21aa'
);
const showAuthPanel = ref(route.query.openAuth === '1');
const authMode = ref<AuthMode>(route.query.openAuth === '1' ? 'form' : 'none');
const loginUrl = ref('');
const authUsername = ref('');
const authPassword = ref('');
const usernameSelector = ref('');
const passwordSelector = ref('');
const submitSelector = ref('');
const bearerToken = ref('');
const cookieHeader = ref('');
const storageStateJson = ref('');

const authModeOptions: Array<{ value: AuthMode; label: string }> = [
  { value: 'none', label: 'Public (None)' },
  { value: 'form', label: 'Form Login' },
  { value: 'bearer', label: 'Bearer Token' },
  { value: 'cookie', label: 'Session Cookie' },
  { value: 'storageState', label: 'StorageState JSON' },
];

const authModeLabel = computed(() => {
  return authModeOptions.find((o) => o.value === authMode.value)?.label ?? 'None';
});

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
    let auth: ScanAuthConfig | undefined;
    if (authMode.value === 'form') {
      if (!authUsername.value.trim() || !authPassword.value) {
        error.value = 'Please enter both username/email and password for Form Login.';
        loading.value = false;
        return;
      }
      auth = {
        type: 'form',
        loginUrl: loginUrl.value.trim() || undefined,
        username: authUsername.value.trim(),
        password: authPassword.value,
        usernameSelector: usernameSelector.value.trim() || undefined,
        passwordSelector: passwordSelector.value.trim() || undefined,
        submitSelector: submitSelector.value.trim() || undefined,
      };
    } else if (authMode.value === 'bearer') {
      if (!bearerToken.value.trim()) {
        error.value = 'Please provide a Bearer token.';
        loading.value = false;
        return;
      }
      auth = { type: 'bearer', bearerToken: bearerToken.value.trim() };
    } else if (authMode.value === 'cookie') {
      if (!cookieHeader.value.trim()) {
        error.value = 'Please provide a Cookie header string.';
        loading.value = false;
        return;
      }
      auth = { type: 'cookie', cookieHeader: cookieHeader.value.trim() };
    } else if (authMode.value === 'storageState') {
      if (!storageStateJson.value.trim()) {
        error.value = 'Please paste valid Playwright storageState JSON.';
        loading.value = false;
        return;
      }
      auth = { type: 'storageState', storageStateJson: storageStateJson.value.trim() };
    }

    const scan = await createScan({
      url: targetUrl,
      maxPages: maxPages.value,
      standard: standard.value,
      auth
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

.auth-panel {
  border: 1px solid var(--color-border);
  border-radius: 0.625rem;
  background: var(--color-bg-input);
  overflow: hidden;
}

.auth-toggle {
  width: 100%;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 0.9rem 1.1rem;
  background: transparent;
  border: none;
  cursor: pointer;
  text-align: left;
  color: var(--color-text-white);
}

.auth-toggle:hover:not(:disabled) {
  background: var(--color-bg-card-hover);
}

.auth-toggle-left {
  display: flex;
  flex-direction: column;
  gap: 0.2rem;
}

.auth-toggle-title {
  font-size: 0.9rem;
  font-weight: 700;
  color: var(--color-text-white);
}

.auth-toggle-sub {
  font-size: 0.78rem;
  color: var(--color-text-muted);
}

.auth-toggle-caret {
  font-size: 0.78rem;
  font-weight: 600;
  color: var(--color-accent);
  white-space: nowrap;
}

.auth-body {
  padding: 1rem 1.1rem 1.15rem;
  border-top: 1px solid var(--color-border);
  background: var(--color-bg-card);
  display: flex;
  flex-direction: column;
  gap: 0.9rem;
}

.auth-security-note {
  margin: 0;
  font-size: 0.78rem;
  line-height: 1.45;
  color: var(--color-text-body);
  padding: 0.6rem 0.8rem;
  border-radius: 0.45rem;
  background: rgba(212, 163, 89, 0.09);
  border: 1px solid rgba(212, 163, 89, 0.28);
}

.auth-mode-tabs {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
}

.auth-mode-btn {
  padding: 0.42rem 0.8rem;
  font-size: 0.8rem;
  font-weight: 600;
  border-radius: 0.45rem;
  border: 1px solid var(--color-border);
  background: var(--color-bg-input);
  color: var(--color-text-body);
  cursor: pointer;
  transition: all 0.15s ease;
}

.auth-mode-btn:hover:not(:disabled) {
  border-color: rgba(212, 163, 89, 0.45);
  color: var(--color-text-white);
}

.auth-mode-btn.active {
  border-color: var(--color-primary);
  background: rgba(217, 93, 36, 0.14);
  color: var(--color-text-white);
}

.auth-fields {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.auth-field-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
  gap: 0.75rem;
}

.auth-field {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
}

.sub-label {
  font-size: 0.78rem;
  font-weight: 600;
  color: var(--color-text-muted);
}

.auth-textarea {
  resize: vertical;
  min-height: 88px;
  font-size: 0.8rem;
}

.auth-advanced {
  font-size: 0.78rem;
  color: var(--color-text-muted);
}

.auth-advanced summary {
  cursor: pointer;
  user-select: none;
}

.auth-advanced-grid {
  margin-top: 0.65rem;
}
</style>
