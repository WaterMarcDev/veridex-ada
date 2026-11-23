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

export function getScanCsvUrl(id: string): string {
  return `${API_BASE}/scans/${id}/report.csv`;
}

