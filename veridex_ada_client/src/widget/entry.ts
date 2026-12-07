// Polyfill global process for environments where browser bundles don't provide process.env
if (typeof (window as any).process === 'undefined') {
  (window as any).process = { env: { NODE_ENV: 'production' } };
}

import { createApp, type App } from 'vue';
import WidgetButton from './components/WidgetButton.vue';
import { WidgetPreferencesManager } from './services/WidgetPreferences';
import { checkWidgetAccess, resolveWidgetApiBase, trackWidgetEvent } from './services/WidgetTelemetry';
import widgetStyles from './styles/widget.css?inline';

// Prevent duplicate initialization
const WIDGET_INITIALIZED_FLAG = '__veridex_ada_widget_initialized__';
if ((window as any)[WIDGET_INITIALIZED_FLAG]) {
  console.warn('Veridex ADA Widget already initialized');
} else {
  (window as any)[WIDGET_INITIALIZED_FLAG] = true;

  // Get configuration from script tag (with fallback for async/deferred/GTM loading)
  const scriptTag = (document.currentScript as HTMLScriptElement | null) ||
    (document.querySelector('script[src*="veridex-ada"]') as HTMLScriptElement | null) ||
    (document.querySelector('script[data-veridex-ada]') as HTMLScriptElement | null);

  const apiBase = resolveWidgetApiBase(
    scriptTag?.getAttribute('data-api-base'),
    scriptTag?.getAttribute('src')
  );
  const siteKey = (scriptTag?.getAttribute('data-site-key') || '').trim();
  const position = (scriptTag?.getAttribute('data-position') || 'bottom-right') as
    'bottom-right' | 'bottom-left' | 'top-right' | 'top-left';

  // Wait for DOM to be ready
  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', () => {
      void initWidget();
    });
  } else {
    void initWidget();
  }

  async function initWidget() {
    try {
      const hostname = window.location?.hostname || '';
      const access = await checkWidgetAccess(apiBase, siteKey, hostname);
      if (!access.allowed) {
        console.warn(`[VeriDex ADA] Widget disabled for '${hostname}': ${access.reason || 'Blocked by administrator'}`);
        return;
      }

      // Create widget container
      const container = document.createElement('div');
      container.id = 'veridex-ada-widget';
      container.setAttribute('role', 'complementary');
      container.setAttribute('aria-label', 'Accessibility Controls');
      document.body.appendChild(container);

      // Create shadow root for style isolation
      const shadow = container.attachShadow({ mode: 'open' });

      // Add styles to shadow DOM
      const styleSheet = document.createElement('style');
      styleSheet.textContent = widgetStyles;
      shadow.appendChild(styleSheet);

      // Create mount point inside shadow DOM
      const mountPoint = document.createElement('div');
      shadow.appendChild(mountPoint);

      // Initialize preferences manager
      const preferencesManager = new WidgetPreferencesManager();
      preferencesManager.applyPreferences();

      let app: App | null = null;
      const teardownIfBlocked = (reason?: string) => {
        console.warn(`[VeriDex ADA] Widget disabled for '${hostname}': ${reason || 'Blocked by administrator'}`);
        preferencesManager.reset();
        app?.unmount();
        container.remove();
      };

      const reportTelemetry = (event: 'panel_open' | 'feature_toggle', feature?: string) => {
        trackWidgetEvent(apiBase, siteKey, event, {
          feature,
          position,
          onBlocked: teardownIfBlocked,
        });
      };

      // Create Vue app
      app = createApp(WidgetButton, {
        position,
        apiBase,
        siteKey,
        preferencesManager,
        onTelemetry: reportTelemetry,
      });

      app.mount(mountPoint);

      // Send session load heartbeat
      trackWidgetEvent(apiBase, siteKey, 'load', {
        position,
        onBlocked: teardownIfBlocked,
      });

      console.log('Veridex ADA Widget initialized');
    } catch (error) {
      console.error('Failed to initialize Veridex ADA Widget:', error);
    }
  }
}
