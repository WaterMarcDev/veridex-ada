import type { CiMetadata } from './scan';

export interface UserDto {
  id: string;
  name: string;
  email: string;
  role: 'user' | 'admin' | string;
  widgetKey: string;
  isActive: boolean;
  createdAt: string;
  lastLoginAt?: string;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: UserDto;
}

export interface WidgetSiteDto {
  id: string;
  userId: string;
  userEmail?: string;
  siteKey: string;
  hostname: string;
  firstSeenAt: string;
  lastSeenAt: string;
  totalLoads: number;
  panelOpens: number;
  lastWidgetVersion?: string;
  lastPosition?: string;
  lastPagePath?: string;
  isBlocked: boolean;
  blockedReason?: string;
  blockedAt?: string;
}

export interface UserWidgetSummaryResponse {
  widgetKey: string;
  totalSites: number;
  activeSites: number;
  blockedSites: number;
  totalLoads: number;
  totalPanelOpens: number;
  sites: WidgetSiteDto[];
  topFeatures: Record<string, number>;
}

export interface AdminRecentScanDto {
  id: string;
  url: string;
  status: string;
  userEmail?: string;
  score?: number;
  violationCount?: number;
  createdAt: string;
  ciMetadata?: CiMetadata | null;
}

export interface CiKeySummaryDto {
  id: string;
  name: string;
  keyPrefix: string;
  createdBy?: string;
  isActive: boolean;
  createdAt: string;
  lastUsedAt?: string;
  revokedAt?: string;
}

export interface CreateCiKeyResponseDto {
  key: CiKeySummaryDto;
  apiKey: string;
  notice: string;
}

export interface AdminOverviewResponse {
  totalUsers: number;
  activeUsers: number;
  totalScans: number;
  completedScans: number;
  averageComplianceScore: number;
  totalWidgetSites: number;
  activeWidgetSites7d: number;
  blockedWidgetSites: number;
  totalWidgetLoads: number;
  totalPanelOpens: number;
  topFeatures: Record<string, number>;
  recentScans: AdminRecentScanDto[];
}

export interface AdminUserSummaryDto {
  id: string;
  name: string;
  email: string;
  role: string;
  widgetKey: string;
  isActive: boolean;
  createdAt: string;
  lastLoginAt?: string;
  scanCount: number;
  averageScore: number;
  widgetSiteCount: number;
  activeWidgetSiteCount: number;
  totalWidgetLoads: number;
  widgetSites: WidgetSiteDto[];
}

export interface BlockedDomainDto {
  domain: string;
  reason?: string;
  blockedAt: string;
}

export interface AdminWidgetInventoryResponse {
  sites: WidgetSiteDto[];
  blockedDomains: BlockedDomainDto[];
}
