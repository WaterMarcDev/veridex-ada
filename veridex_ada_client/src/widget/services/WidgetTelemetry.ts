const WIDGET_VERSION = '1.1.0';
const SESSION_LOAD_KEY_PREFIX = '__veridex_ada_loaded__';

export function resolveWidgetApiBase(explicitBase?: string | null, scriptSrc?: string | null): string {
  const cleanedExplicit = (explicitBase || '').trim().replace(/\/+$/, '');
  if (cleanedExplicit) return cleanedExplicit;

  if (scriptSrc) {
    try {
      const parsed = new URL(scriptSrc, typeof window !== 'undefined' ? window.location.href : undefined);
      if (parsed.origin && parsed.origin !== 'null') {
        return parsed.origin;
      }
    } catch {
      // Ignore malformed scriptSrc
    }
  }

  return '';
}

export async function checkWidgetAccess(
  apiBase: string,
  siteKey: string,
  hostname: string
): Promise<{ allowed: boolean; reason?: string }> {
  if (!apiBase || !hostname) {
    return { allowed: true };
  }

  try {
    const controller = typeof AbortController !== 'undefined' ? new AbortController() : null;
    const timeoutId = controller ? setTimeout(() => controller.abort(), 1800) : null;

    const params = new URLSearchParams({
      host: hostname,
      ...(siteKey ? { siteKey } : {}),
    });

    const response = await fetch(`${apiBase}/api/widget/config?${params.toString()}`, {
      method: 'GET',
      signal: controller?.signal,
    });

    if (timeoutId) clearTimeout(timeoutId);

    if (!response.ok) {
      return { allowed: true };
    }

    const data = (await response.json()) as { allowed?: boolean; reason?: string };
    return {
      allowed: data.allowed !== false,
      reason: data.reason,
    };
  } catch {
    // Fail open on network timeouts or offline sandboxes so accessibility tools stay available
    return { allowed: true };
  }
}

export function trackWidgetEvent(
  apiBase: string,
  siteKey: string,
  event: 'load' | 'panel_open' | 'feature_toggle',
  options?: {
    feature?: string;
    position?: string;
    onBlocked?: (reason?: string) => void;
  }
): void {
  if (!apiBase || !siteKey || typeof window === 'undefined') {
    return;
  }

  const hostname = window.location?.hostname || '';
  if (!hostname) return;

  if (event === 'load') {
    try {
      const sessionKey = `${SESSION_LOAD_KEY_PREFIX}:${siteKey}:${hostname}`;
      if (window.sessionStorage?.getItem(sessionKey)) {
        return;
      }
      window.sessionStorage?.setItem(sessionKey, '1');
    } catch {
      // Ignore storage access errors in sandboxed iframes
    }
  }

  const payload = JSON.stringify({
    siteKey,
    host: hostname,
    event,
    feature: options?.feature,
    pagePath: window.location?.pathname || '/',
    widgetVersion: WIDGET_VERSION,
    position: options?.position,
  });

  try {
    fetch(`${apiBase}/api/widget/telemetry`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: payload,
      keepalive: true,
    })
      .then(async (res) => {
        if (res.status === 403 && options?.onBlocked) {
          let reason: string | undefined;
          try {
            const body = await res.json();
            reason = body?.reason;
          } catch {
            // ignore
          }
          options.onBlocked(reason);
        }
      })
      .catch(() => {
        // Silently ignore telemetry network errors so host site console stays clean
      });
  } catch {
    // Never break host page
  }
}
