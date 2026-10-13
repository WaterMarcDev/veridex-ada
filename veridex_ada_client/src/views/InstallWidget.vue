<template>
  <div class="install-widget">
    <div class="container">
      <h1 class="title">Install Veridex ADA Widget</h1>
      <p class="subtitle">
        Add accessibility controls to any website with a simple copy-paste snippet
      </p>

      <div class="config-card">
        <h2 class="section-title">Configuration</h2>
        <div class="form-group">
          <label for="publicUrl" class="label">Deployed Veridex ADA URL</label>
          <input
            id="publicUrl"
            v-model="publicUrl"
            type="url"
            class="input"
            placeholder="https://YOUR-VERIDEX-ADA-DOMAIN.example"
          />
          <p class="help-text">
            Enter the public URL where this Veridex ADA instance is deployed. 
            Use localhost for local testing only.
          </p>
        </div>

        <div class="form-group">
          <label for="position" class="label">Widget Position</label>
          <select id="position" v-model="position" class="input">
            <option value="bottom-right">Bottom Right</option>
            <option value="bottom-left">Bottom Left</option>
            <option value="top-right">Top Right</option>
            <option value="top-left">Top Left</option>
          </select>
        </div>
      </div>

      <div class="snippet-card">
        <div class="snippet-header">
          <h2 class="section-title">Installation Snippet</h2>
          <button @click="copySnippet" class="btn btn-primary">
            {{ copied ? 'Copied!' : 'Copy to Clipboard' }}
          </button>
        </div>
        
        <div v-if="!publicUrl" class="warning-message">
          ⚠️ Please configure the deployment URL above to generate the snippet
        </div>

        <pre class="code-block"><code>{{ snippet }}</code></pre>
      </div>

      <div class="instructions-card">
        <h2 class="section-title">Installation Instructions</h2>
        
        <div class="instruction-step">
          <div class="step-number">1</div>
          <div class="step-content">
            <h3 class="step-title">Deploy Veridex ADA</h3>
            <p>Ensure Veridex ADA is deployed and accessible at a public HTTPS URL. 
            Update the URL in the configuration above.</p>
          </div>
        </div>

        <div class="instruction-step">
          <div class="step-number">2</div>
          <div class="step-content">
            <h3 class="step-title">Copy the Snippet</h3>
            <p>Click "Copy to Clipboard" to copy the installation code.</p>
          </div>
        </div>

        <div class="instruction-step">
          <div class="step-number">3</div>
          <div class="step-content">
            <h3 class="step-title">Paste into Your Website</h3>
            <p>Add the snippet to your website's HTML, preferably before the closing &lt;/body&gt; tag. 
            This works with plain HTML, WordPress, React, Vue, and other frameworks.</p>
          </div>
        </div>

        <div class="instruction-step">
          <div class="step-number">4</div>
          <div class="step-content">
            <h3 class="step-title">Verify</h3>
            <p>Load your website and look for the accessibility button. 
            Click it to open the widget and test the controls.</p>
          </div>
        </div>
      </div>

      <div class="features-card">
        <h2 class="section-title">Widget Features</h2>
        <ul class="features-list">
          <li>✨ Keyboard accessible and responsive</li>
          <li>📱 Works on mobile and desktop</li>
          <li>🎨 Increase/decrease text size</li>
          <li>🔆 Enhanced contrast mode</li>
          <li>⚪ Grayscale mode</li>
          <li>🔗 Underline all links</li>
          <li>📖 Readable font option</li>
          <li>📏 Increase text spacing</li>
          <li>🎯 Highlight keyboard focus</li>
          <li>⚡ Reduce animations</li>
          <li>💾 Preference persistence</li>
          <li>🔒 Shadow DOM isolation</li>
        </ul>
      </div>

      <div class="notes-card">
        <h2 class="section-title">Important Notes</h2>
        <ul class="notes-list">
          <li>
            The widget provides <strong>display and navigation preferences</strong>, 
            but does not automatically fix all accessibility issues.
          </li>
          <li>
            It is <strong>not a replacement</strong> for semantic HTML, keyboard testing, 
            screen reader testing, or fixing underlying website defects.
          </li>
          <li>
            Installing the widget <strong>does not guarantee</strong> WCAG or ADA compliance.
          </li>
          <li>
            Production deployments require <strong>HTTPS</strong>.
          </li>
          <li>
            The widget works independently and does not require the audit API to function.
          </li>
        </ul>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, computed } from 'vue';

const publicUrl = ref('http://localhost:5000');
const position = ref('bottom-right');
const copied = ref(false);

const snippet = computed(() => {
  const url = publicUrl.value || 'https://YOUR-VERIDEX-ADA-DOMAIN.example';
  const widgetPath = url.endsWith('/') ? 'widget/veridex-ada.js' : '/widget/veridex-ada.js';
  
  return `<!-- Veridex ADA Accessibility Widget -->
<script
  src="${url}${widgetPath}"
  data-api-base="${url}"
  data-position="${position.value}"
  defer
><\/script>
<!-- End Veridex ADA Accessibility Widget -->`;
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
  padding: 2rem 1rem;
}

.container {
  max-width: 900px;
  margin: 0 auto;
}

.title {
  font-size: 2rem;
  font-weight: 700;
  text-align: center;
  margin-bottom: 0.5rem;
}

.subtitle {
  text-align: center;
  color: var(--color-gray-600);
  margin-bottom: 2rem;
}

.config-card,
.snippet-card,
.instructions-card,
.features-card,
.notes-card {
  background: white;
  border-radius: 0.5rem;
  border: 1px solid var(--color-gray-200);
  padding: 2rem;
  margin-bottom: 2rem;
}

.section-title {
  font-size: 1.5rem;
  font-weight: 600;
  margin-bottom: 1.5rem;
}

.form-group {
  margin-bottom: 1.5rem;
}

.form-group:last-child {
  margin-bottom: 0;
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

.snippet-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1.5rem;
}

.warning-message {
  padding: 1rem;
  background: #fef3c7;
  border: 1px solid #f59e0b;
  border-radius: 0.375rem;
  color: #92400e;
  margin-bottom: 1rem;
  font-size: 0.875rem;
}

.code-block {
  background: #1f2937;
  color: #f9fafb;
  padding: 1.5rem;
  border-radius: 0.375rem;
  overflow-x: auto;
  font-family: 'Monaco', 'Courier New', monospace;
  font-size: 0.875rem;
  line-height: 1.6;
}

.code-block code {
  white-space: pre;
}

.instruction-step {
  display: flex;
  gap: 1.5rem;
  margin-bottom: 2rem;
}

.instruction-step:last-child {
  margin-bottom: 0;
}

.step-number {
  flex-shrink: 0;
  width: 40px;
  height: 40px;
  border-radius: 50%;
  background: var(--color-primary);
  color: white;
  display: flex;
  align-items: center;
  justify-content: center;
  font-weight: 700;
  font-size: 1.125rem;
}

.step-content {
  flex: 1;
}

.step-title {
  font-size: 1.125rem;
  font-weight: 600;
  margin-bottom: 0.5rem;
}

.step-content p {
  color: var(--color-gray-600);
  font-size: 0.875rem;
  line-height: 1.6;
}

.features-list,
.notes-list {
  list-style: none;
  padding: 0;
}

.features-list li {
  padding: 0.5rem 0;
  font-size: 0.875rem;
  color: var(--color-gray-700);
}

.notes-list li {
  padding: 0.75rem 0;
  color: var(--color-gray-700);
  font-size: 0.875rem;
  line-height: 1.6;
  border-bottom: 1px solid var(--color-gray-200);
}

.notes-list li:last-child {
  border-bottom: none;
}

.notes-list strong {
  color: var(--color-gray-900);
  font-weight: 600;
}
</style>
