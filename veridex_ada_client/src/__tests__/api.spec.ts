import { describe, it, expect } from 'vitest';
import { getScanPdfUrl } from '../services/api';

describe('API Services', () => {
  it('generates correct PDF report URL for scan ID', () => {
    const scanId = 'test-scan-123';
    const url = getScanPdfUrl(scanId);
    expect(url).toContain(`/scans/${scanId}/report.pdf`);
  });
});
