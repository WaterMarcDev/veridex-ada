<template>
  <div class="install-widget">
    <div class="container">
      <div class="page-header">
        <div class="eyebrow">EMBEDDABLE ACCESSIBILITY SUITE</div>
        <h1 class="title">Install VeriDex ADA Widget</h1>
        <p class="subtitle">
          Deliver client-side accessibility remediation with a zero-dependency snippet
        </p>
      </div>

      <div class="config-card">
        <h2 class="section-title">Deployment Configuration</h2>
        <div class="form-group">
          <div class="label-row">
            <label for="publicUrl" class="label">Hosted VeriDex ADA Base URL</label>
            <button
              v-if="detectedOrigin && publicUrl !== detectedOrigin"
              type="button"
              class="btn-link"
              @click="publicUrl = detectedOrigin"
            >
              Use Current Domain ({{ detectedOrigin }})
            </button>
          </div>
          <input
            id="publicUrl"
            v-model="publicUrl"
            type="url"
            class="input"
            placeholder="https://YOUR-VERIDEX-ADA-DOMAIN.example"
          />
          <p class="help-text">
            Automatically detected from your current deployment address. Adjust only if your API is hosted on a separate custom domain.
          </p>
        </div>

        <div class="form-group">
          <label for="position" class="label">Widget Dock Position</label>
          <select id="position" v-model="position" class="input select-input">
            <option value="bottom-right">Bottom Right (Default)</option>
            <option value="bottom-left">Bottom Left</option>
            <option value="top-right">Top Right</option>
            <option value="top-left">Top Left</option>
          </select>
        </div>
      </div>

      <div class="snippet-card">
        <div class="snippet-header">
          <div>
            <h2 class="section-title">Embed Code Snippet</h2>
            <p class="snippet-desc">Paste this HTML snippet right before your closing &lt;/body&gt; tag</p>
          </div>
          <button @click="copySnippet" class="btn btn-primary">
            {{ copied ? 'Copied!' : 'Copy to Clipboard' }}
          </button>
        </div>
        
        <div v-if="!publicUrl" class="warning-message">
          ⚠️ Please specify the deployment URL above to populate the snippet
        </div>

        <div class="code-container">
          <pre class="code-block"><code>{{ snippet }}</code></pre>
        </div>
      </div>

      <div class="instructions-card">
        <h2 class="section-title">Quick Installation Workflow</h2>
        
        <div class="instruction-step">
          <div class="step-number">1</div>
          <div class="step-content">
            <h3 class="step-title">Deploy VeriDex ADA Engine</h3>
            <p>Ensure your VeriDex ADA instance is live on an HTTPS domain. The widget asset is served from <code>/widget/veridex-ada.js</code>.</p>
          </div>
        </div>

        <div class="instruction-step">
          <div class="step-number">2</div>
          <div class="step-content">
            <h3 class="step-title">Copy Snippet</h3>
            <p>Select your preferred floating dock position and copy the snippet above.</p>
          </div>
        </div>

        <div class="instruction-step">
          <div class="step-number">3</div>
          <div class="step-content">
            <h3 class="step-title">Embed in Your Application</h3>
            <p>Insert into your web template, HTML layout, WordPress header/footer, React/Next.js root layout, or Vue application index.</p>
          </div>
        </div>

        <div class="instruction-step">
          <div class="step-number">4</div>
          <div class="step-content">
            <h3 class="step-title">Live Accessibility Controls</h3>
            <p>The floating VeriDex ADA trigger will render inside a Shadow DOM, shielding your parent CSS while enabling instant user modifications.</p>
          </div>
        </div>
      </div>

      <div class="grid-two-col">
        <div class="features-card">
          <h2 class="section-title">Remediation Features</h2>
          <ul class="features-list">
            <li>
              <svg class="feat-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <polyline points="4 7 4 4 20 4 20 7"/><line x1="9" y1="20" x2="15" y2="20"/><line x1="12" y1="4" x2="12" y2="20"/>
              </svg>
              <span>Text Scaling (up to +5 levels)</span>
            </li>
            <li>
              <svg class="feat-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <circle cx="12" cy="12" r="10"/><path d="M12 2a10 10 0 0 0 0 20z" fill="currentColor"/>
              </svg>
              <span>High Contrast Inversion</span>
            </li>
            <li>
              <svg class="feat-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <circle cx="12" cy="12" r="10"/><line x1="4.93" y1="4.93" x2="19.07" y2="19.07"/>
              </svg>
              <span>Full Grayscale Rendering</span>
            </li>
            <li>
              <svg class="feat-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71"/><path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"/>
              </svg>
              <span>Force Link Underlines</span>
            </li>
            <li>
              <svg class="feat-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <path d="M4 19.5A2.5 2.5 0 0 1 6.5 17H20"/><path d="M6.5 2H20v20H6.5A2.5 2.5 0 0 1 4 19.5v-15A2.5 2.5 0 0 1 6.5 2z"/>
              </svg>
              <span>High-Legibility Sans Typography</span>
            </li>
            <li>
              <svg class="feat-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <line x1="3" y1="6" x2="21" y2="6"/><line x1="3" y1="12" x2="21" y2="12"/><line x1="3" y1="18" x2="21" y2="18"/>
              </svg>
              <span>Expanded Letter & Line Spacing</span>
            </li>
            <li>
              <svg class="feat-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <circle cx="12" cy="12" r="10"/><circle cx="12" cy="12" r="6"/><circle cx="12" cy="12" r="2"/>
              </svg>
              <span>High-Visibility Focus Outline</span>
            </li>
            <li>
              <svg class="feat-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2"/>
              </svg>
              <span>Motion Suppression (prefers-reduced-motion)</span>
            </li>
            <li>
              <svg class="feat-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"/><polyline points="17 21 17 13 7 13 7 21"/><polyline points="7 3 7 8 15 8"/>
              </svg>
              <span>User Preference Persistence (LocalStorage)</span>
            </li>
            <li>
              <svg class="feat-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <rect x="3" y="11" width="18" height="11" rx="2" ry="2"/><path d="M7 11V7a5 5 0 0 1 10 0v4"/>
              </svg>
              <span>Shadow DOM Style Encapsulation</span>
            </li>
          </ul>
        </div>

        <div class="notes-card">
          <h2 class="section-title">Legal & Technical Notes</h2>
          <ul class="notes-list">
            <li>
              The widget provides <strong>immediate display and navigation accommodations</strong> for end-users, but does not alter source HTML.
            </li>
            <li>
              It is <strong>not a substitute</strong> for remediating underlying structural issues such as missing form labels, invalid keyboard traps, or bad ARIA roles.
            </li>
            <li>
              Full ADA and WCAG 2.1 compliance requires combining this widget with our <strong>Automated Diagnostics Engine</strong> and routine manual audits.
            </li>
            <li>
              Production usage requires serving via <strong>HTTPS</strong>.
            </li>
          </ul>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, computed } from 'vue';

function detectBaseUrl(): string {
  if (typeof window !== 'undefined' && window.location?.origin) {
    // If in local Vite dev server on port 5173, point to backend on 5000
    if (window.location.hostname === 'localhost' && window.location.port === '5173') {
      return 'http://localhost:5000';
    }
    // When deployed (e.g. https://wmttest.co.in), automatically pick up the live domain
    return window.location.origin;
  }
  return 'http://localhost:5000';
}

const detectedOrigin = typeof window !== 'undefined' && window.location?.origin ? window.location.origin : '';
const publicUrl = ref(import.meta.env.VITE_PUBLIC_URL || detectBaseUrl());
const position = ref('bottom-right');
const copied = ref(false);

const snippet = computed(() => {
  const rawUrl = (publicUrl.value || detectBaseUrl()).trim();
  const normalizedUrl = rawUrl.replace(/\/+$/, '');
  
  return `<!-- VeriDex ADA Accessibility Widget -->
<script
  src="${normalizedUrl}/widget/veridex-ada.js"
  data-api-base="${normalizedUrl}"
  data-position="${position.value}"
  defer
><\/script>
<!-- End VeriDex ADA Accessibility Widget -->`;
});

async function copySnippet() {
  try {
    await navigator.clipboard.writeText(snippet.value);
    copied.value = true;
    setTimeout(() => {
      copied.value = false;
    }, 2000);
  } catch (err) {
    alert('Failed to copy to clipboard. Please copy manually.');
  }
}
</script>

<style scoped>
.install-widget {
  padding: 3rem 1.5rem 5rem;
}

.container {
  max-width: 960px;
  margin: 0 auto;
}

.page-header {
  text-align: center;
  margin-bottom: 2.5rem;
}

.eyebrow {
  font-size: 0.75rem;
  font-weight: 700;
  letter-spacing: 0.14em;
  color: var(--color-primary);
  margin-bottom: 0.5rem;
}

.title {
  font-size: 2.25rem;
  font-weight: 800;
  color: #ffffff;
  letter-spacing: -0.02em;
  margin-bottom: 0.5rem;
}

.subtitle {
  color: #94a3b8;
  font-size: 1rem;
}

.config-card,
.snippet-card,
.instructions-card,
.features-card,
.notes-card {
  background: var(--color-bg-card);
  border-radius: 0.75rem;
  border: 1px solid var(--color-border-subtle);
  padding: 2.25rem;
  margin-bottom: 2rem;
  box-shadow: 0 4px 20px rgba(0, 0, 0, 0.25);
}

.section-title {
  font-size: 1.25rem;
  font-weight: 700;
  color: #ffffff;
  margin-bottom: 1.25rem;
}

.snippet-desc {
  color: #94a3b8;
  font-size: 0.875rem;
  margin-top: -0.75rem;
  margin-bottom: 1.25rem;
}

.form-group {
  margin-bottom: 1.5rem;
}

.form-group:last-child {
  margin-bottom: 0;
}

.label-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}

.label {
  display: block;
  font-weight: 600;
  color: #e2e8f0;
  font-size: 0.875rem;
}

.btn-link {
  background: none;
  border: none;
  color: var(--color-primary);
  font-size: 0.75rem;
  font-weight: 600;
  cursor: pointer;
  padding: 0;
  text-decoration: underline;
}

.btn-link:hover {
  color: var(--color-accent);
}

.select-input {
  background: var(--color-bg-input);
  color: #ffffff;
}

.help-text {
  margin-top: 0.5rem;
  font-size: 0.8125rem;
  color: #64748b;
}

.snippet-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  margin-bottom: 1rem;
}

.warning-message {
  padding: 0.875rem 1rem;
  background: rgba(245, 158, 11, 0.15);
  border: 1px solid rgba(245, 158, 11, 0.3);
  border-radius: 0.375rem;
  color: #fbbf24;
  margin-bottom: 1rem;
  font-size: 0.875rem;
}

.code-container {
  border-radius: 0.5rem;
  border: 1px solid rgba(255, 106, 0, 0.25);
  overflow: hidden;
}

.code-block {
  background: #090e1a;
  color: #ff9d42;
  padding: 1.5rem;
  overflow-x: auto;
  font-family: 'JetBrains Mono', 'Fira Code', 'Monaco', monospace;
  font-size: 0.875rem;
  line-height: 1.6;
}

.instruction-step {
  display: flex;
  gap: 1.5rem;
  margin-bottom: 1.75rem;
}

.instruction-step:last-child {
  margin-bottom: 0;
}

.step-number {
  flex-shrink: 0;
  width: 38px;
  height: 38px;
  border-radius: 50%;
  background: var(--color-primary);
  color: white;
  display: flex;
  align-items: center;
  justify-content: center;
  font-weight: 800;
  font-size: 1rem;
  box-shadow: 0 4px 12px var(--color-primary-glow);
}

.step-content {
  flex: 1;
}

.step-title {
  font-size: 1.05rem;
  font-weight: 700;
  color: #ffffff;
  margin-bottom: 0.35rem;
}

.step-content p {
  color: #94a3b8;
  font-size: 0.875rem;
  line-height: 1.6;
}

.step-content code {
  background: #131d33;
  color: var(--color-accent);
  padding: 0.2rem 0.4rem;
  border-radius: 4px;
  font-size: 0.8125rem;
}

.grid-two-col {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(320px, 1fr));
  gap: 1.5rem;
}

.features-list,
.notes-list {
  list-style: none;
  padding: 0;
}

.features-list li {
  padding: 0.5rem 0;
  font-size: 0.875rem;
  color: #cbd5e1;
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.feat-icon-svg {
  width: 16px;
  height: 16px;
  color: var(--color-primary);
  flex-shrink: 0;
}

.notes-list li {
  padding: 0.75rem 0;
  color: #94a3b8;
  font-size: 0.875rem;
  line-height: 1.6;
  border-bottom: 1px solid var(--color-border-subtle);
}

.notes-list li:last-child {
  border-bottom: none;
}

.notes-list strong {
  color: #ffffff;
  font-weight: 600;
}
</style>
