import type { ScanRequest, ScanResponse } from '../types/scan';
import type {
  AdminOverviewResponse,
  AdminUserSummaryDto,
  AdminWidgetInventoryResponse,
  CiKeySummaryDto,
  CreateCiKeyResponseDto,
  UserDto,
  UserWidgetSummaryResponse,
} from '../types/auth';
import { useAuth, refreshSession, clearSession } from '../stores/auth';

const API_BASE = import.meta.env.VITE_API_BASE || '/api';

export interface DownloadProgress {
  stage: 'generating' | 'downloading' | 'complete';
  percent: number | null;
  loadedBytes: number;
  totalBytes: number | null;
}

async function authorizedFetch(url: string, options?: RequestInit, retried = false): Promise<Response> {
  const { accessToken } = useAuth();
  const headers = new Headers(options?.headers);

  if (accessToken.value) {
    headers.set('Authorization', `Bearer ${accessToken.value}`);
  }

  const response = await fetch(url, {
    ...options,
    headers,
  });

  if (response.status === 401 && !retried) {
    const refreshed = await refreshSession();
    if (refreshed) {
      return authorizedFetch(url, options, true);
    }
    clearSession();
    if (typeof window !== 'undefined' && !window.location.pathname.startsWith('/login')) {
      window.location.href = '/login';
    }
  }

  return response;
}

async function fetchJson<T>(url: string, options?: RequestInit): Promise<T> {
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...((options?.headers as Record<string, string>) || {}),
  };

  const response = await authorizedFetch(url, {
    ...options,
    headers,
  });

  if (!response.ok) {
    let msg = `HTTP ${response.status}${response.statusText ? ` (${response.statusText})` : ''}`;
    try {
      const error = await response.json();
      if (error?.error) msg = error.error;
      else if (error?.message) msg = error.message;
    } catch {
      if (response.status === 502) {
        msg = 'Backend API is currently offline or unreachable (502 Bad Gateway). Please verify that the .NET backend service is running.';
      } else if (response.status === 503) {
        msg = 'Backend service is temporarily unavailable (503 Service Unavailable).';
      } else if (response.status === 504) {
        msg = 'Backend request timed out (504 Gateway Timeout).';
      } else if (response.status === 404) {
        msg = `API endpoint not found (404 Not Found): ${url}`;
      }
    }
    throw new Error(msg);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json();
}

export async function createScan(request: ScanRequest): Promise<ScanResponse> {
  return fetchJson<ScanResponse>(`${API_BASE}/scans`, {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export async function getScan(id: string): Promise<ScanResponse> {
  return fetchJson<ScanResponse>(`${API_BASE}/scans/${id}`);
}

export async function getAllScans(limit = 100): Promise<ScanResponse[]> {
  return fetchJson<ScanResponse[]>(`${API_BASE}/scans?limit=${limit}`);
}

export async function deleteScan(id: string): Promise<void> {
  await fetchJson<void>(`${API_BASE}/scans/${id}`, { method: 'DELETE' });
}

export async function deleteAllScans(): Promise<void> {
  await fetchJson<void>(`${API_BASE}/scans`, { method: 'DELETE' });
}

export async function getHealth(): Promise<{ status: string; timestamp: string; version: string; storage?: string }> {
  const response = await fetch(`${API_BASE}/health`);
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}`);
  }
  return response.json();
}

export function getScanPdfUrl(id: string): string {
  return `${API_BASE}/scans/${id}/report.pdf`;
}

export function getScanCsvUrl(id: string): string {
  return `${API_BASE}/scans/${id}/report.csv`;
}

export async function downloadReportWithProgress(
  url: string,
  fallbackFilename: string,
  expectedMimePart: string,
  onProgress?: (progress: DownloadProgress) => void
): Promise<void> {
  onProgress?.({ stage: 'generating', percent: null, loadedBytes: 0, totalBytes: null });

  const response = await authorizedFetch(url);
  if (!response.ok) {
    let msg = `HTTP ${response.status}: Failed to download report`;
    try {
      const json = await response.json();
      if (json.error) msg = json.error;
    } catch {}
    throw new Error(msg);
  }

  const contentType = response.headers.get('content-type') || '';
  if (expectedMimePart && contentType && !contentType.toLowerCase().includes(expectedMimePart)) {
    const text = await response.text();
    try {
      const json = JSON.parse(text);
      throw new Error(json.error || 'Server returned an unexpected file format.');
    } catch {
      throw new Error('Server returned an unexpected file format.');
    }
  }

  const rawLength = response.headers.get('content-length');
  const totalBytes = rawLength ? parseInt(rawLength, 10) : null;

  let filename = fallbackFilename;
  const disposition = response.headers.get('content-disposition');
  if (disposition && disposition.includes('filename=')) {
    const match = disposition.match(/filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/);
    if (match && match[1]) {
      filename = match[1].replace(/['"]/g, '');
    }
  }

  let blob: Blob;
  if (response.body && typeof response.body.getReader === 'function') {
    const reader = response.body.getReader();
    const chunks: Uint8Array[] = [];
    let loadedBytes = 0;

    onProgress?.({
      stage: 'downloading',
      percent: totalBytes ? 0 : null,
      loadedBytes: 0,
      totalBytes,
    });

    while (true) {
      const { done, value } = await reader.read();
      if (done) break;
      if (value) {
        chunks.push(value);
        loadedBytes += value.byteLength;
        const percent = totalBytes && totalBytes > 0
          ? Math.min(100, Math.round((loadedBytes / totalBytes) * 100))
          : null;
        onProgress?.({
          stage: 'downloading',
          percent,
          loadedBytes,
          totalBytes,
        });
      }
    }

    blob = new Blob(chunks as BlobPart[], { type: contentType || 'application/octet-stream' });
  } else {
    blob = await response.blob();
  }

  onProgress?.({
    stage: 'complete',
    percent: 100,
    loadedBytes: blob.size,
    totalBytes: blob.size,
  });

  const blobUrl = window.URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = blobUrl;
  a.download = filename;
  document.body.appendChild(a);
  a.click();
  document.body.removeChild(a);
  window.URL.revokeObjectURL(blobUrl);
}

// Widget & Admin Endpoints
export async function getMyWidgetSites(): Promise<UserWidgetSummaryResponse> {
  return fetchJson<UserWidgetSummaryResponse>(`${API_BASE}/widget/my-sites`);
}

export async function getAdminOverview(): Promise<AdminOverviewResponse> {
  return fetchJson<AdminOverviewResponse>(`${API_BASE}/admin/overview`);
}

export async function getAdminUsers(): Promise<AdminUserSummaryDto[]> {
  return fetchJson<AdminUserSummaryDto[]>(`${API_BASE}/admin/users`);
}

export async function updateAdminUserStatus(id: string, isActive: boolean): Promise<UserDto> {
  return fetchJson<UserDto>(`${API_BASE}/admin/users/${id}/status`, {
    method: 'PATCH',
    body: JSON.stringify({ isActive }),
  });
}

export async function getAdminWidgetSites(): Promise<AdminWidgetInventoryResponse> {
  return fetchJson<AdminWidgetInventoryResponse>(`${API_BASE}/admin/widget-sites`);
}

export async function blockWidgetSite(
  hostname: string,
  options?: { siteKey?: string; globalBlock?: boolean; reason?: string }
): Promise<{ message: string }> {
  return fetchJson<{ message: string }>(`${API_BASE}/admin/widget-sites/block`, {
    method: 'POST',
    body: JSON.stringify({
      hostname,
      siteKey: options?.siteKey,
      globalBlock: options?.globalBlock ?? true,
      reason: options?.reason,
    }),
  });
}

export async function unblockWidgetSite(
  hostname: string,
  options?: { siteKey?: string; globalUnblock?: boolean }
): Promise<{ message: string }> {
  return fetchJson<{ message: string }>(`${API_BASE}/admin/widget-sites/unblock`, {
    method: 'POST',
    body: JSON.stringify({
      hostname,
      siteKey: options?.siteKey,
      globalUnblock: options?.globalUnblock ?? true,
    }),
  });
}

// CI/CD API Key Management (Admin JWT)
export async function getCiKeys(): Promise<CiKeySummaryDto[]> {
  return fetchJson<CiKeySummaryDto[]>(`${API_BASE}/ci/keys`);
}

export async function createCiKey(name: string, createdBy?: string): Promise<CreateCiKeyResponseDto> {
  return fetchJson<CreateCiKeyResponseDto>(`${API_BASE}/ci/keys`, {
    method: 'POST',
    body: JSON.stringify({ name, createdBy }),
  });
}

export async function rotateCiKey(id: string): Promise<CreateCiKeyResponseDto> {
  return fetchJson<CreateCiKeyResponseDto>(`${API_BASE}/ci/keys/${id}/rotate`, {
    method: 'POST',
  });
}

export async function revokeCiKey(id: string): Promise<void> {
  await fetchJson<void>(`${API_BASE}/ci/keys/${id}`, {
    method: 'DELETE',
  });
}
