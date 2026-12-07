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
          <div class="input-with-icon">
            <svg class="input-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <path d="M18 10h-1.26A8 8 0 1 0 9 20h9a5 5 0 0 0 0-10z" />
            </svg>
            <input
              id="publicUrl"
              v-model="publicUrl"
              type="url"
              spellcheck="false"
              class="input input-mono"
              placeholder="https://YOUR-VERIDEX-ADA-DOMAIN.example"
            />
          </div>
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
            <p class="snippet-desc">Select your target framework and copy the integration snippet</p>
          </div>
          <button @click="copySnippet" class="btn btn-primary">
            {{ copied ? 'Copied!' : 'Copy to Clipboard' }}
          </button>
        </div>

        <div class="framework-tabs">
          <button 
            type="button" 
            :class="['tab-btn', { active: framework === 'html' }]"
            @click="framework = 'html'"
          >
            HTML / WordPress / Webflow
          </button>
          <button 
            type="button" 
            :class="['tab-btn', { active: framework === 'react' }]"
            @click="framework = 'react'"
          >
            Next.js / React
          </button>
          <button 
            type="button" 
            :class="['tab-btn', { active: framework === 'vue' }]"
            @click="framework = 'vue'"
          >
            Vue / Nuxt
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
            <p>Select your preferred floating dock position, framework, and copy the snippet above.</p>
          </div>
        </div>

        <div class="instruction-step">
          <div class="step-number">3</div>
          <div class="step-content">
            <h3 class="step-title">Embed Before Closing &lt;/body&gt; Tag</h3>
            <p>Paste the snippet right before the closing <code>&lt;/body&gt;</code> tag of your HTML template, in your WordPress Footer scripts, or in your Next.js/Vue root layout. Using <code>defer</code> ensures non-blocking, zero-impact page load.</p>
          </div>
        </div>

        <div class="instruction-step">
          <div class="step-number">4</div>
          <div class="step-content">
            <h3 class="step-title">Live Accessibility Controls &amp; Tracking</h3>
            <p>The floating VeriDex ADA trigger mounts inside a Shadow DOM and automatically reports verified site impressions under your personal site key.</p>
          </div>
        </div>
      </div>

      <!-- My Deployed Websites Live Analytics -->
      <div class="sites-card">
        <div class="sites-header">
          <div>
            <div class="eyebrow">WIDGET TELEMETRY</div>
            <h2 class="section-title">My Deployed Websites</h2>
            <p class="snippet-desc">Websites actively loading your widget snippet (<code v-if="siteKey">{{ siteKey }}</code>)</p>
          </div>
          <button type="button" class="btn btn-secondary" @click="loadWidgetSites" :disabled="loadingSites">
            {{ loadingSites ? 'Refreshing...' : 'Refresh Status' }}
          </button>
        </div>

        <div v-if="widgetSummary" class="sites-kpi-row">
          <div class="sites-kpi">
            <span class="sites-kpi-num">{{ widgetSummary.totalSites }}</span>
            <span class="sites-kpi-lbl">Connected Sites</span>
          </div>
          <div class="sites-kpi">
            <span class="sites-kpi-num">{{ widgetSummary.activeSites }}</span>
            <span class="sites-kpi-lbl">Active (7d)</span>
          </div>
          <div class="sites-kpi">
            <span class="sites-kpi-num">{{ widgetSummary.totalLoads.toLocaleString() }}</span>
            <span class="sites-kpi-lbl">Widget Loads</span>
          </div>
          <div class="sites-kpi">
            <span class="sites-kpi-num">{{ widgetSummary.totalPanelOpens.toLocaleString() }}</span>
            <span class="sites-kpi-lbl">Panel Opens</span>
          </div>
        </div>

        <div v-if="!widgetSummary || widgetSummary.sites.length === 0" class="sites-empty">
          No websites have checked in with your site key yet. Embed the snippet above and load your website to verify live telemetry.
        </div>

        <div v-else class="sites-table-wrap">
          <table class="sites-table">
            <thead>
              <tr>
                <th>Domain</th>
                <th>Loads</th>
                <th>Panel Opens</th>
                <th>Last Seen</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="site in widgetSummary.sites" :key="site.id">
                <td class="site-host">{{ site.hostname }}</td>
                <td class="mono">{{ site.totalLoads.toLocaleString() }}</td>
                <td class="mono">{{ site.panelOpens.toLocaleString() }}</td>
                <td class="muted">{{ new Date(site.lastSeenAt).toLocaleString() }}</td>
                <td>
                  <span :class="['badge', site.isBlocked ? 'badge-error' : 'badge-success']">
                    {{ site.isBlocked ? 'Blocked by Admin' : 'Active' }}
                  </span>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <div class="features-showcase-card">
        <div class="showcase-header">
          <div class="eyebrow">FULL COMPLIANCE SUITE</div>
          <h2 class="section-title">Comprehensive Remediation Capabilities</h2>
          <p class="section-desc">18+ real-time accommodations, built-in voice screen reader, and 5 one-click accessibility profiles</p>
        </div>

        <div class="features-categories-grid">
          <!-- Category 1: Assistive Reading Tools -->
          <div class="feature-category">
            <div class="category-header">
              <span class="cat-icon">🎙️</span>
              <h3 class="category-title">Assistive Reading Tools</h3>
            </div>
            <ul class="cat-list">
              <li>
                <strong>Screen Reader / Text-to-Speech (TTS):</strong> Native Web Speech voice reader with Play, Pause, Resume, Stop, 4 speed rates (0.8x–1.5x), and sentence-level click-to-read highlighting.
              </li>
              <li>
                <strong>Reading Mask / Focus Ruler:</strong> Interactive horizontal spotlight guide tracking mouse coordinates to assist reading focus and prevent cognitive drift.
              </li>
              <li>
                <strong>High-Contrast Large Cursor:</strong> Enlarged custom SVG pointer for visitors with fine motor or low-vision impairments.
              </li>
            </ul>
          </div>

          <!-- Category 2: One-Click Profiles -->
          <div class="feature-category">
            <div class="category-header">
              <span class="cat-icon">🛡️</span>
              <h3 class="category-title">5 One-Click Accessibility Profiles</h3>
            </div>
            <ul class="cat-list">
              <li>
                <strong>⚡ Seizure Safe Profile:</strong> Eliminates animations, keyframe transitions, and rapid motion to protect photosensitive visitors.
              </li>
              <li>
                <strong>👁️ Vision Impaired Profile:</strong> Boosts font sizes (+2 levels), applies high-contrast inversion, and guarantees hyperlink underlines.
              </li>
              <li>
                <strong>🧠 ADHD Friendly Profile:</strong> Activates the focused reading ruler, highlights semantic headings, and suppresses visual distractions.
              </li>
              <li>
                <strong>📖 Cognitive & Dyslexia Profile:</strong> Applies dyslexia-friendly geometric typography, widens line/letter tracking, and tags headings.
              </li>
              <li>
                <strong>🖐️ Motor Skills Profile:</strong> Activates the large cursor, enhances focus borders, and increases hit-targets for easier clicking.
              </li>
            </ul>
          </div>

          <!-- Category 3: Typography & Layout -->
          <div class="feature-category">
            <div class="category-header">
              <span class="cat-icon">🔤</span>
              <h3 class="category-title">Typography & Layout</h3>
            </div>
            <ul class="cat-list">
              <li>
                <strong>Text Scaling:</strong> User-controlled typography enlargement (-2 to +5 steps) without breaking responsive layouts.
              </li>
              <li>
                <strong>Dyslexia-Friendly Sans:</strong> Replaces stylized fonts with clean, universally readable sans-serif typography.
              </li>
              <li>
                <strong>Heading Hierarchy Highlighter:</strong> Visual badges tagging all <code>&lt;h1&gt;</code>–<code>&lt;h6&gt;</code> landmarks across the DOM.
              </li>
              <li>
                <strong>Force Left Alignment:</strong> Aligns justified or centered text to the left for cognitive readability.
              </li>
              <li>
                <strong>Force Link Underlines:</strong> Ensures all hyperlinks display unambiguous underlines.
              </li>
              <li>
                <strong>Expanded Line & Letter Spacing:</strong> Increases line-height and kerning for tracking clarity.
              </li>
            </ul>
          </div>

          <!-- Category 4: Visual & Cognitive -->
          <div class="feature-category">
            <div class="category-header">
              <span class="cat-icon">🎨</span>
              <h3 class="category-title">Visual & Sensory Controls</h3>
            </div>
            <ul class="cat-list">
              <li>
                <strong>High Contrast Inversion:</strong> Inverts color spectrum with a 1.3x contrast multiplier for photophobia and cataracts.
              </li>
              <li>
                <strong>Full Grayscale Mode:</strong> Converts all elements to monochrome, eliminating color fatigue and sensory overload.
              </li>
              <li>
                <strong>High-Visibility Focus Outline:</strong> Bold outline surrounding active keyboard focus targets.
              </li>
              <li>
                <strong>Motion Suppression:</strong> Enforces <code>prefers-reduced-motion</code> to disable auto-carousels and parallax scroll.
              </li>
              <li>
                <strong>Hide Distracting Media:</strong> Suppresses decorative photos, canvas, and video backgrounds on demand.
              </li>
            </ul>
          </div>
        </div>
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
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue';
import { useAuth } from '../stores/auth';
import { getMyWidgetSites } from '../services/api';
import type { UserWidgetSummaryResponse } from '../types/auth';

const auth = useAuth();
const siteKey = computed(() => auth.user.value?.widgetKey || '');
const widgetSummary = ref<UserWidgetSummaryResponse | null>(null);
const loadingSites = ref(false);

async function loadWidgetSites() {
  if (!auth.isAuthenticated.value) return;
  loadingSites.value = true;
  try {
    widgetSummary.value = await getMyWidgetSites();
  } catch {
    // Ignore silently on initial render
  } finally {
    loadingSites.value = false;
  }
}

onMounted(loadWidgetSites);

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
const framework = ref<'html' | 'react' | 'vue'>('html');
const copied = ref(false);

const snippet = computed(() => {
  const rawUrl = (publicUrl.value || detectBaseUrl()).trim();
  const normalizedUrl = rawUrl.replace(/\/+$/, '');
  const keyAttr = siteKey.value;

  if (framework.value === 'react') {
    return `// In your app/layout.tsx (Next.js App Router) or pages/_app.tsx
import Script from 'next/script';

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="en">
      <body>
        {children}
        <Script
          src="${normalizedUrl}/widget/veridex-ada.js"
          data-api-base="${normalizedUrl}"${keyAttr ? `\n          data-site-key="${keyAttr}"` : ''}
          data-position="${position.value}"
          strategy="afterInteractive"
        />
      </body>
    </html>
  );
}`;
  }

  if (framework.value === 'vue') {
    return `<!-- In index.html or app.vue (Nuxt 3 useHead) -->
<script
  src="${normalizedUrl}/widget/veridex-ada.js"
  data-api-base="${normalizedUrl}"${keyAttr ? `\n  data-site-key="${keyAttr}"` : ''}
  data-position="${position.value}"
  defer
><\/script>`;
  }

  return `<!-- VeriDex ADA Accessibility Widget -->
<!-- Paste immediately before the closing </body> tag of your website -->
<script
  src="${normalizedUrl}/widget/veridex-ada.js"
  data-api-base="${normalizedUrl}"${keyAttr ? `\n  data-site-key="${keyAttr}"` : ''}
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
  font-size: 2.35rem;
  color: var(--color-text-title);
  margin-bottom: 0.5rem;
}

.subtitle {
  color: var(--color-text-body);
  font-size: 1rem;
}

.config-card,
.snippet-card,
.instructions-card,
.features-showcase-card,
.notes-card {
  background: var(--color-bg-card);
  border-radius: 0.75rem;
  border: 1px solid var(--color-border);
  padding: 2.25rem;
  margin-bottom: 2rem;
}

.section-title {
  font-size: 1.35rem;
  color: var(--color-text-title);
  margin-bottom: 1.25rem;
}

.section-desc {
  color: var(--color-text-body);
  font-size: 0.875rem;
  margin-top: -0.75rem;
  margin-bottom: 1.5rem;
}

.snippet-desc {
  color: var(--color-text-body);
  font-size: 0.875rem;
  margin-top: -0.75rem;
  margin-bottom: 1.25rem;
}

.framework-tabs {
  display: flex;
  gap: 0.5rem;
  margin-bottom: 1rem;
  border-bottom: 1px solid var(--color-border-subtle);
  padding-bottom: 0.5rem;
  overflow-x: auto;
  -webkit-overflow-scrolling: touch;
  scrollbar-width: none;
}

.framework-tabs::-webkit-scrollbar {
  display: none;
}

.tab-btn {
  background: var(--color-bg-surface-soft);
  border: 1px solid transparent;
  color: var(--color-text-body);
  padding: 0.5rem 1rem;
  border-radius: 0.375rem;
  font-size: 0.8125rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.2s ease;
  flex-shrink: 0;
  white-space: nowrap;
}

.tab-btn:hover {
  color: var(--color-text-white);
  background: var(--color-bg-surface-hover);
}

.tab-btn.active {
  background: var(--color-primary-glow);
  border-color: var(--color-primary);
  color: var(--color-text-white);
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
  color: var(--color-text-title);
  font-size: 0.875rem;
  margin-bottom: 0.5rem;
}

.label-row .label {
  margin-bottom: 0;
}

.btn-link {
  background: none;
  border: none;
  color: var(--color-accent);
  font-size: 0.75rem;
  font-weight: 600;
  cursor: pointer;
  padding: 0;
  text-decoration: underline;
}

.btn-link:hover {
  color: var(--color-text-white);
}

.help-text {
  margin-top: 0.5rem;
  font-size: 0.8125rem;
  color: var(--color-text-muted);
}

.snippet-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  margin-bottom: 1rem;
}

.warning-message {
  padding: 0.875rem 1rem;
  background: var(--color-badge-warning-bg);
  border: 1px solid var(--color-badge-warning-border);
  border-radius: 0.375rem;
  color: var(--color-badge-warning-text);
  margin-bottom: 1rem;
  font-size: 0.875rem;
}

.code-container {
  border-radius: 0.5rem;
  border: 1px solid var(--color-border);
  overflow: hidden;
  max-width: 100%;
}

.code-block {
  background: var(--color-bg-code);
  color: var(--color-accent);
  padding: 1.5rem;
  overflow-x: auto;
  font-family: var(--font-mono);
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
  color: var(--color-text-white);
  margin-bottom: 0.35rem;
}

.step-content p {
  color: var(--color-text-body);
  font-size: 0.875rem;
  line-height: 1.6;
}

.step-content code {
  background: var(--color-bg-code);
  color: var(--color-accent);
  padding: 0.2rem 0.4rem;
  border-radius: 4px;
  font-size: 0.8125rem;
  border: 1px solid var(--color-border-subtle);
}

/* Features Showcase Card & Categories Grid */
.features-categories-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 320px), 1fr));
  gap: 1.5rem;
}

.feature-category {
  background: var(--color-bg-elevated);
  border: 1px solid var(--color-border);
  border-radius: 0.625rem;
  padding: 1.25rem 1.5rem;
}

.category-header {
  display: flex;
  align-items: center;
  gap: 0.625rem;
  margin-bottom: 1rem;
  border-bottom: 1px solid var(--color-border-subtle);
  padding-bottom: 0.5rem;
}

.cat-icon {
  font-size: 1.25rem;
}

.category-title {
  font-size: 1.05rem;
  font-weight: 700;
  color: var(--color-text-white);
}

.cat-list {
  list-style: none;
  padding: 0;
  margin: 0;
}

.cat-list li {
  padding: 0.625rem 0;
  font-size: 0.84rem;
  color: var(--color-text-body);
  line-height: 1.55;
  border-bottom: 1px solid var(--color-border-subtle);
}

.cat-list li:last-child {
  border-bottom: none;
}

.cat-list strong {
  color: var(--color-text-title);
  font-weight: 600;
}

.notes-list {
  list-style: none;
  padding: 0;
}

.notes-list li {
  padding: 0.75rem 0;
  color: var(--color-text-body);
  font-size: 0.875rem;
  line-height: 1.6;
  border-bottom: 1px solid var(--color-border-subtle);
}

.notes-list li:last-child {
  border-bottom: none;
}

.notes-list strong {
  color: var(--color-text-white);
  font-weight: 600;
}

@media (max-width: 640px) {
  .install-widget {
    padding: 2rem 1rem 4rem;
  }

  .title {
    font-size: 1.75rem;
  }

  .config-card,
  .snippet-card,
  .instructions-card,
  .features-showcase-card,
  .notes-card {
    padding: 1.25rem 1rem;
  }

  .snippet-header {
    flex-direction: column;
    align-items: stretch;
    gap: 0.75rem;
  }

  .snippet-header .btn {
    width: 100%;
  }

  .features-categories-grid {
    grid-template-columns: 1fr;
    gap: 1rem;
  }

  .feature-category {
    padding: 1rem;
  }

  .instruction-step {
    gap: 1rem;
  }

  .step-number {
    width: 32px;
    height: 32px;
    font-size: 0.875rem;
  }
}

.sites-card {
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
  border-radius: 12px;
  padding: 2rem;
  margin-bottom: 2rem;
}

.sites-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-end;
  gap: 1rem;
  flex-wrap: wrap;
  margin-bottom: 1.5rem;
}

.sites-kpi-row {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));
  gap: 0.85rem;
  margin-bottom: 1.5rem;
}

.sites-kpi {
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  border-radius: 8px;
  padding: 0.9rem 1rem;
  display: flex;
  flex-direction: column;
}

.sites-kpi-num {
  font-family: var(--font-serif);
  font-size: 1.75rem;
  font-weight: 600;
  color: var(--color-text-white);
}

.sites-kpi-lbl {
  font-size: 0.75rem;
  color: var(--color-text-muted);
  text-transform: uppercase;
  letter-spacing: 0.06em;
}

.sites-empty {
  color: var(--color-text-muted);
  font-size: 0.9rem;
  padding: 0.75rem 0;
}

.sites-table-wrap {
  overflow-x: auto;
}

.sites-table {
  width: 100%;
  border-collapse: collapse;
  min-width: 520px;
}

.sites-table th {
  text-align: left;
  font-size: 0.74rem;
  text-transform: uppercase;
  letter-spacing: 0.08em;
  color: var(--color-text-muted);
  padding: 0.65rem 0.5rem;
  border-bottom: 1px solid var(--color-border);
}

.sites-table td {
  padding: 0.75rem 0.5rem;
  border-bottom: 1px solid var(--color-border-subtle);
  font-size: 0.875rem;
}

.site-host {
  color: var(--color-text-title);
  font-weight: 600;
}

.mono {
  font-family: var(--font-mono);
}

.muted {
  color: var(--color-text-muted);
  font-size: 0.8rem;
}
</style>
