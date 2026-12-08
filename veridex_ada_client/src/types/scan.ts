export interface ScanAuthConfig {
  type?: 'none' | 'form' | 'bearer' | 'cookie' | 'storageState';
  loginUrl?: string;
  username?: string;
  password?: string;
  usernameSelector?: string;
  passwordSelector?: string;
  submitSelector?: string;
  bearerToken?: string;
  cookieHeader?: string;
  storageStateJson?: string;
}

export interface ScanRequest {
  url: string;
  maxPages?: number;
  standard?: string;
  auth?: ScanAuthConfig;
}

export interface ScanProgress {
  stage: string;
  message: string;
  percent: number;
  pagesCompleted: number;
  pagesDiscovered: number;
  maxPages: number;
  currentUrl?: string;
  updatedAt: string;
}

export interface CiMetadata {
  source?: string;
  repository?: string;
  branch?: string;
  prNumber?: number;
  commitSha?: string;
  ciKeyId?: string;
  ciKeyName?: string;
}

export interface ViolationImpactSummary {
  critical: number;
  serious: number;
  moderate: number;
  minor: number;
  unknown: number;
  totalViolations: number;
  totalFailingNodes: number;
}

export interface ScanResponse {
  id: string;
  status: 'pending' | 'scanning' | 'completed' | 'failed';
  url: string;
  createdAt: string;
  completedAt?: string;
  result?: ScanResult;
  error?: string;
  progress?: ScanProgress | null;
  summary?: ViolationImpactSummary | null;
  ciMetadata?: CiMetadata | null;
}

export interface PageScanSummary {
  url: string;
  title: string;
  score: number;
  violationCount: number;
  passCount: number;
  scanDurationSeconds: number;
}

export interface ScanResult {
  score: number;
  scoringVersion: string;
  standard?: string;
  violationCount: number;
  passCount: number;
  incompleteCount: number;
  violations: Violation[];
  passes: Pass[];
  incomplete: Incomplete[];
  metadata: PageMetadata;
  scanDurationSeconds: number;
  scannedPages?: PageScanSummary[];
  authWallDetected?: boolean;
  authWallReason?: string;
  redirectedToLoginCount?: number;
  skippedDuplicatePagesCount?: number;
  authenticatedModeUsed?: string;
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
