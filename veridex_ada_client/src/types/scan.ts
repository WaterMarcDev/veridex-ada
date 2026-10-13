export interface ScanRequest {
  url: string;
}

export interface ScanResponse {
  id: string;
  status: 'pending' | 'scanning' | 'completed' | 'failed';
  url: string;
  createdAt: string;
  completedAt?: string;
  result?: ScanResult;
  error?: string;
}

export interface ScanResult {
  score: number;
  scoringVersion: string;
  violationCount: number;
  passCount: number;
  incompleteCount: number;
  violations: Violation[];
  passes: Pass[];
  incomplete: Incomplete[];
  metadata: PageMetadata;
  scanDurationSeconds: number;
}

export interface Violation {
  id: string;
  impact: string;
  description: string;
  help: string;
  helpUrl: string;
  tags: string[];
  nodes: ViolationNode[];
}

export interface ViolationNode {
  html: string;
  target: string;
  failureSummary: string;
}

export interface Pass {
  id: string;
  description: string;
  help: string;
  nodeCount: number;
}

export interface Incomplete {
  id: string;
  impact: string;
  description: string;
  help: string;
  nodeCount: number;
}

export interface PageMetadata {
  title: string;
  url: string;
  scannedAt: string;
}
