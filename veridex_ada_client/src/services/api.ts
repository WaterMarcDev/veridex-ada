import type { ScanRequest, ScanResponse } from '../types/scan';

const API_BASE = import.meta.env.VITE_API_BASE || '/api';

async function fetchJson<T>(url: string, options?: RequestInit): Promise<T> {
  const response = await fetch(url, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      ...options?.headers
    }
  });

  if (!response.ok) {
    const error = await response.json().catch(() => ({ error: 'Request failed' }));
    throw new Error(error.error || `HTTP ${response.status}`);
  }

  return response.json();
}

export async function createScan(request: ScanRequest): Promise<ScanResponse> {
  return fetchJson<ScanResponse>(`${API_BASE}/scans`, {
    method: 'POST',
    body: JSON.stringify(request)
  });
}

export async function getScan(id: string): Promise<ScanResponse> {
  return fetchJson<ScanResponse>(`${API_BASE}/scans/${id}`);
}

export async function getAllScans(limit = 100): Promise<ScanResponse[]> {
  return fetchJson<ScanResponse[]>(`${API_BASE}/scans?limit=${limit}`);
}

export async function deleteScan(id: string): Promise<void> {
  await fetch(`${API_BASE}/scans/${id}`, { method: 'DELETE' });
}

export async function deleteAllScans(): Promise<void> {
  await fetch(`${API_BASE}/scans`, { method: 'DELETE' });
}

export async function getHealth(): Promise<{ status: string; timestamp: string; version: string }> {
  return fetchJson(`${API_BASE}/health`);
}

export function getScanPdfUrl(id: string): string {
  return `${API_BASE}/scans/${id}/report.pdf`;
}

