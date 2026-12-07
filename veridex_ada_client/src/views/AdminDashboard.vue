<template>
  <div class="admin-page">
    <div class="container">
      <div class="page-header">
        <div>
          <div class="eyebrow">ADMINISTRATIVE GOVERNANCE</div>
          <h1 class="title">Platform Intelligence &amp; Moderation</h1>
          <p class="subtitle">Monitor user audits, track live widget installations, and manage domain restrictions.</p>
        </div>
        <button @click="loadAll" class="btn btn-secondary" :disabled="loading">
          {{ loading ? 'Refreshing...' : 'Refresh Data' }}
        </button>
      </div>

      <div class="tab-bar" role="tablist">
        <button
          type="button"
          :class="['tab-pill', { active: activeTab === 'overview' }]"
          @click="activeTab = 'overview'"
        >
          Overview &amp; Analytics
        </button>
        <button
          type="button"
          :class="['tab-pill', { active: activeTab === 'users' }]"
          @click="activeTab = 'users'"
        >
          Users ({{ users.length }})
        </button>
        <button
          type="button"
          :class="['tab-pill', { active: activeTab === 'widgets' }]"
          @click="activeTab = 'widgets'"
        >
          Widget Moderation ({{ widgetSites.length }})
        </button>
      </div>

      <div v-if="error" class="alert-error">{{ error }}</div>
      <div v-if="statusNotice" class="alert-success">{{ statusNotice }}</div>

      <!-- TAB 1: OVERVIEW -->
      <div v-if="activeTab === 'overview' && overview" class="section-stack">
        <div class="kpi-grid">
          <div class="kpi-card">
            <div class="kpi-label">Registered Users</div>
            <div class="kpi-value">{{ overview.totalUsers }}</div>
            <div class="kpi-meta">{{ overview.activeUsers }} active accounts</div>
          </div>
          <div class="kpi-card">
            <div class="kpi-label">Audits Executed</div>
            <div class="kpi-value">{{ overview.totalScans }}</div>
            <div class="kpi-meta">{{ overview.completedScans }} completed · Avg {{ overview.averageComplianceScore }}/100</div>
          </div>
          <div class="kpi-card">
            <div class="kpi-label">Active Widget Sites (7d)</div>
            <div class="kpi-value">{{ overview.activeWidgetSites7d }}</div>
            <div class="kpi-meta">{{ overview.totalWidgetSites }} total · {{ overview.blockedWidgetSites }} blocked</div>
          </div>
          <div class="kpi-card">
            <div class="kpi-label">Widget Impressions</div>
            <div class="kpi-value">{{ overview.totalWidgetLoads.toLocaleString() }}</div>
            <div class="kpi-meta">{{ overview.totalPanelOpens.toLocaleString() }} control panel opens</div>
          </div>
        </div>

        <div class="two-col">
          <div class="panel-card">
            <h2 class="panel-title">Top Accommodations Activated</h2>
            <p class="panel-desc">Real-time accessibility adjustments used by end-visitors across embedded sites.</p>
            <div v-if="Object.keys(overview.topFeatures).length === 0" class="empty-note">
              No widget interaction telemetry recorded yet.
            </div>
            <div v-else class="feature-bars">
              <div v-for="(count, key) in overview.topFeatures" :key="key" class="feature-bar-row">
                <div class="feature-bar-label">
                  <span class="feature-name">{{ formatFeatureName(String(key)) }}</span>
                  <span class="feature-count">{{ count }}</span>
                </div>
                <div class="bar-track">
                  <div class="bar-fill" :style="{ width: barPercent(count, maxFeatureCount) + '%' }"></div>
                </div>
              </div>
            </div>
          </div>

          <div class="panel-card">
            <h2 class="panel-title">Recent Platform Audits</h2>
            <p class="panel-desc">Latest accessibility evaluations initiated across all users.</p>
            <div v-if="overview.recentScans.length === 0" class="empty-note">No scans yet.</div>
            <div v-else class="recent-list">
              <div v-for="scan in overview.recentScans" :key="scan.id" class="recent-item">
                <div class="recent-main">
                  <span class="recent-url">{{ scan.url }}</span>
                  <span class="recent-sub">{{ scan.userEmail || 'Anonymous' }} · {{ formatDate(scan.createdAt) }}</span>
                </div>
                <div class="recent-right">
                  <span v-if="scan.score != null" class="score-pill">{{ scan.score }}</span>
                  <span :class="['badge', statusBadgeClass(scan.status)]">{{ scan.status }}</span>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- TAB 2: USERS -->
      <div v-if="activeTab === 'users'" class="section-stack">
        <div class="toolbar">
          <input
            v-model="userSearch"
            type="search"
            class="search-input"
            placeholder="Filter users by name, email, or widget domain..."
          />
        </div>

        <div class="panel-card table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>User</th>
                <th>Role</th>
                <th>Audits</th>
                <th>Avg Score</th>
                <th>Widget Sites</th>
                <th>Loads</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              <template v-for="u in filteredUsers" :key="u.id">
                <tr>
                  <td>
                    <div class="cell-primary">{{ u.name }}</div>
                    <div class="cell-secondary">{{ u.email }}</div>
                  </td>
                  <td>
                    <span :class="['badge', u.role === 'admin' ? 'badge-warning' : 'badge-info']">{{ u.role }}</span>
                  </td>
                  <td class="mono">{{ u.scanCount }}</td>
                  <td class="mono">{{ u.scanCount ? u.averageScore : '—' }}</td>
                  <td>
                    <button
                      type="button"
                      class="link-toggle"
                      @click="toggleExpandUser(u.id)"
                      :disabled="u.widgetSites.length === 0"
                    >
                      {{ u.widgetSiteCount }} site{{ u.widgetSiteCount === 1 ? '' : 's' }}
                      <span v-if="u.widgetSites.length">({{ expandedUsers[u.id] ? 'hide' : 'view' }})</span>
                    </button>
                  </td>
                  <td class="mono">{{ u.totalWidgetLoads.toLocaleString() }}</td>
                  <td>
                    <span :class="['badge', u.isActive ? 'badge-success' : 'badge-error']">
                      {{ u.isActive ? 'Active' : 'Suspended' }}
                    </span>
                  </td>
                  <td>
                    <button
                      v-if="u.id !== auth.user.value?.id"
                      type="button"
                      class="btn btn-sm"
                      :class="u.isActive ? 'btn-danger' : 'btn-secondary'"
                      @click="toggleUserActive(u)"
                    >
                      {{ u.isActive ? 'Suspend' : 'Restore' }}
                    </button>
                    <span v-else class="cell-secondary">Current Admin</span>
                  </td>
                </tr>
                <tr v-if="expandedUsers[u.id] && u.widgetSites.length" class="expand-row">
                  <td colspan="8">
                    <div class="sub-sites">
                      <div v-for="site in u.widgetSites" :key="site.id" class="sub-site-chip">
                        <div>
                          <strong>{{ site.hostname }}</strong>
                          <span class="cell-secondary"> · {{ site.totalLoads }} loads · Last seen {{ formatDate(site.lastSeenAt) }}</span>
                        </div>
                        <button
                          type="button"
                          class="btn btn-sm"
                          :class="site.isBlocked ? 'btn-secondary' : 'btn-danger'"
                          @click="site.isBlocked ? handleUnblock(site.hostname, site.siteKey) : handleBlock(site.hostname, site.siteKey)"
                        >
                          {{ site.isBlocked ? 'Unblock' : 'Block Widget' }}
                        </button>
                      </div>
                    </div>
                  </td>
                </tr>
              </template>
            </tbody>
          </table>
        </div>
      </div>

      <!-- TAB 3: WIDGET MODERATION & BLOCKING -->
      <div v-if="activeTab === 'widgets'" class="section-stack">
        <div class="panel-card">
          <h2 class="panel-title">Block Widget on a Website</h2>
          <p class="panel-desc">
            Blocks take effect immediately via real-time config enforcement—the widget refuses to render and telemetry is rejected on blocked domains.
          </p>
          <form @submit.prevent="submitManualBlock" class="block-form">
            <input
              v-model="manualBlockHost"
              type="text"
              class="input"
              placeholder="e.g. unauthorized-site.com"
              required
            />
            <input
              v-model="manualBlockReason"
              type="text"
              class="input"
              placeholder="Reason (optional, e.g. Policy violation)"
            />
            <button type="submit" class="btn btn-danger">Block Domain Globally</button>
          </form>
        </div>

        <div v-if="blockedDomains.length" class="panel-card">
          <h2 class="panel-title">Global Domain Blocklist ({{ blockedDomains.length }})</h2>
          <div class="blocked-list">
            <div v-for="b in blockedDomains" :key="b.domain" class="blocked-item">
              <div>
                <div class="cell-primary">{{ b.domain }}</div>
                <div class="cell-secondary">{{ b.reason || 'Blocked by administrator' }} · {{ formatDate(b.blockedAt) }}</div>
              </div>
              <button type="button" class="btn btn-secondary btn-sm" @click="handleUnblock(b.domain)">
                Unblock
              </button>
            </div>
          </div>
        </div>

        <div class="panel-card table-wrap">
          <h2 class="panel-title" style="margin-bottom: 1rem;">All Widget Installations</h2>
          <div v-if="widgetSites.length === 0" class="empty-note">No widget installations have checked in yet.</div>
          <table v-else class="data-table">
            <thead>
              <tr>
                <th>Domain</th>
                <th>Owner</th>
                <th>Loads</th>
                <th>Panel Opens</th>
                <th>Last Seen</th>
                <th>Status</th>
                <th>Moderation</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="site in widgetSites" :key="site.id">
                <td>
                  <div class="cell-primary">{{ site.hostname }}</div>
                  <div class="cell-secondary mono">{{ site.lastPagePath || '/' }}</div>
                </td>
                <td class="cell-secondary">{{ site.userEmail || site.userId }}</td>
                <td class="mono">{{ site.totalLoads.toLocaleString() }}</td>
                <td class="mono">{{ site.panelOpens.toLocaleString() }}</td>
                <td class="cell-secondary">{{ formatDate(site.lastSeenAt) }}</td>
                <td>
                  <span :class="['badge', site.isBlocked ? 'badge-error' : 'badge-success']">
                    {{ site.isBlocked ? 'Blocked' : 'Active' }}
                  </span>
                </td>
                <td>
                  <div class="btn-group">
                    <button
                      v-if="!site.isBlocked"
                      type="button"
                      class="btn btn-danger btn-sm"
                      @click="handleBlock(site.hostname, site.siteKey)"
                    >
                      Block
                    </button>
                    <button
                      v-else
                      type="button"
                      class="btn btn-secondary btn-sm"
                      @click="handleUnblock(site.hostname, site.siteKey)"
                    >
                      Unblock
                    </button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue';
import {
  getAdminOverview,
  getAdminUsers,
  getAdminWidgetSites,
  updateAdminUserStatus,
  blockWidgetSite,
  unblockWidgetSite,
} from '../services/api';
import { useAuth } from '../stores/auth';
import type {
  AdminOverviewResponse,
  AdminUserSummaryDto,
  BlockedDomainDto,
  WidgetSiteDto,
} from '../types/auth';

const auth = useAuth();
const activeTab = ref<'overview' | 'users' | 'widgets'>('overview');
const loading = ref(true);
const error = ref('');
const statusNotice = ref('');

const overview = ref<AdminOverviewResponse | null>(null);
const users = ref<AdminUserSummaryDto[]>([]);
const widgetSites = ref<WidgetSiteDto[]>([]);
const blockedDomains = ref<BlockedDomainDto[]>([]);

const userSearch = ref('');
const expandedUsers = ref<Record<string, boolean>>({});
const manualBlockHost = ref('');
const manualBlockReason = ref('');

const maxFeatureCount = computed(() => {
  if (!overview.value) return 1;
  const vals = Object.values(overview.value.topFeatures);
  return vals.length ? Math.max(...vals) : 1;
});

const filteredUsers = computed(() => {
  const q = userSearch.value.trim().toLowerCase();
  if (!q) return users.value;
  return users.value.filter(
    (u) =>
      u.name.toLowerCase().includes(q) ||
      u.email.toLowerCase().includes(q) ||
      u.widgetSites.some((s) => s.hostname.toLowerCase().includes(q))
  );
});

async function loadAll() {
  loading.value = true;
  error.value = '';
  try {
    const [ov, us, wi] = await Promise.all([
      getAdminOverview(),
      getAdminUsers(),
      getAdminWidgetSites(),
    ]);
    overview.value = ov;
    users.value = us;
    widgetSites.value = wi.sites;
    blockedDomains.value = wi.blockedDomains;
  } catch (err: any) {
    error.value = err?.message || 'Failed to load admin analytics.';
  } finally {
    loading.value = false;
  }
}

function toggleExpandUser(id: string) {
  expandedUsers.value[id] = !expandedUsers.value[id];
}

async function toggleUserActive(user: AdminUserSummaryDto) {
  try {
    await updateAdminUserStatus(user.id, !user.isActive);
    statusNotice.value = `${user.email} is now ${!user.isActive ? 'active' : 'suspended'}.`;
    await loadAll();
  } catch (err: any) {
    error.value = err?.message || 'Failed to update user status.';
  }
}

async function handleBlock(hostname: string, siteKey?: string) {
  const reason = window.prompt(`Reason for blocking widget on ${hostname}:`, 'Disabled by administrator');
  if (reason === null) return;
  try {
    const res = await blockWidgetSite(hostname, {
      siteKey,
      globalBlock: !siteKey,
      reason: reason || undefined,
    });
    statusNotice.value = res.message;
    await loadAll();
  } catch (err: any) {
    error.value = err?.message || 'Failed to block website.';
  }
}

async function handleUnblock(hostname: string, siteKey?: string) {
  try {
    const res = await unblockWidgetSite(hostname, {
      siteKey,
      globalUnblock: !siteKey,
    });
    statusNotice.value = res.message;
    await loadAll();
  } catch (err: any) {
    error.value = err?.message || 'Failed to unblock website.';
  }
}

async function submitManualBlock() {
  if (!manualBlockHost.value.trim()) return;
  try {
    const res = await blockWidgetSite(manualBlockHost.value.trim(), {
      globalBlock: true,
      reason: manualBlockReason.value.trim() || undefined,
    });
    statusNotice.value = res.message;
    manualBlockHost.value = '';
    manualBlockReason.value = '';
    await loadAll();
  } catch (err: any) {
    error.value = err?.message || 'Failed to block domain.';
  }
}

function barPercent(count: number, max: number): number {
  return Math.max(6, Math.round((count / Math.max(1, max)) * 100));
}

function formatFeatureName(key: string): string {
  return key
    .replace(/_/g, ' ')
    .replace(/\b\w/g, (l) => l.toUpperCase());
}

function formatDate(iso?: string): string {
  if (!iso) return '—';
  return new Date(iso).toLocaleDateString('en-US', {
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

function statusBadgeClass(status: string): string {
  if (status === 'completed') return 'badge-success';
  if (status === 'failed') return 'badge-error';
  return 'badge-info';
}

onMounted(loadAll);
</script>

<style scoped>
.admin-page {
  padding: 2.5rem 0 4rem;
}

.page-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-end;
  gap: 1.5rem;
  flex-wrap: wrap;
  margin-bottom: 2rem;
}

.eyebrow {
  font-size: 0.72rem;
  color: var(--color-accent);
  margin-bottom: 0.45rem;
}

.title {
  font-size: 2.4rem;
  line-height: 1.12;
  margin-bottom: 0.35rem;
}

.subtitle {
  color: var(--color-text-body);
  font-size: 0.95rem;
}

.tab-bar {
  display: flex;
  gap: 0.5rem;
  flex-wrap: wrap;
  border-bottom: 1px solid var(--color-border);
  padding-bottom: 0.85rem;
  margin-bottom: 1.75rem;
}

.tab-pill {
  background: transparent;
  border: 1px solid var(--color-border);
  color: var(--color-text-body);
  padding: 0.55rem 1rem;
  border-radius: 6px;
  font-size: 0.875rem;
  font-weight: 600;
  transition: all 0.2s ease;
}

.tab-pill.active {
  background: rgba(217, 93, 36, 0.14);
  border-color: var(--color-primary);
  color: var(--color-text-white);
}

.section-stack {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
}

.kpi-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
  gap: 1.15rem;
}

.kpi-card {
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
  border-radius: 10px;
  padding: 1.35rem 1.45rem;
}

.kpi-label {
  font-size: 0.78rem;
  text-transform: uppercase;
  letter-spacing: 0.08em;
  color: var(--color-text-muted);
  margin-bottom: 0.45rem;
}

.kpi-value {
  font-family: var(--font-serif);
  font-size: 2.35rem;
  font-weight: 600;
  color: var(--color-text-white);
  line-height: 1.1;
  margin-bottom: 0.35rem;
}

.kpi-meta {
  font-size: 0.8rem;
  color: var(--color-text-body);
}

.two-col {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(340px, 1fr));
  gap: 1.25rem;
}

.panel-card {
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
  border-radius: 10px;
  padding: 1.5rem;
}

.panel-title {
  font-size: 1.4rem;
  margin-bottom: 0.25rem;
}

.panel-desc {
  font-size: 0.875rem;
  color: var(--color-text-muted);
  margin-bottom: 1.15rem;
}

.feature-bars {
  display: flex;
  flex-direction: column;
  gap: 0.85rem;
}

.feature-bar-label {
  display: flex;
  justify-content: space-between;
  font-size: 0.85rem;
  margin-bottom: 0.3rem;
}

.feature-name {
  color: var(--color-text-title);
}

.feature-count {
  font-family: var(--font-mono);
  color: var(--color-accent);
}

.bar-track {
  height: 6px;
  background: var(--color-bg-surface-hover);
  border-radius: 3px;
  overflow: hidden;
}

.bar-fill {
  height: 100%;
  background: var(--color-primary);
  border-radius: 3px;
}

.recent-list {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.recent-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  padding-bottom: 0.75rem;
  border-bottom: 1px solid var(--color-border-subtle);
}

.recent-item:last-child {
  border-bottom: none;
  padding-bottom: 0;
}

.recent-main {
  display: flex;
  flex-direction: column;
  min-width: 0;
}

.recent-url {
  color: var(--color-text-title);
  font-weight: 600;
  font-size: 0.88rem;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.recent-sub {
  font-size: 0.78rem;
  color: var(--color-text-muted);
}

.recent-right {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  flex-shrink: 0;
}

.score-pill {
  font-family: var(--font-mono);
  font-weight: 600;
  font-size: 0.82rem;
  padding: 0.2rem 0.5rem;
  border-radius: 4px;
  background: var(--color-bg-surface-hover);
  color: var(--color-text-white);
}

.toolbar {
  display: flex;
  gap: 1rem;
}

.search-input, .input {
  padding: 0.65rem 0.9rem;
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  border-radius: 6px;
  color: var(--color-text-white);
  font-family: var(--font-sans);
  font-size: 0.9rem;
}

.search-input {
  width: 100%;
  max-width: 420px;
}

.table-wrap {
  overflow-x: auto;
}

.data-table {
  width: 100%;
  border-collapse: collapse;
  min-width: 680px;
}

.data-table th {
  text-align: left;
  font-size: 0.74rem;
  text-transform: uppercase;
  letter-spacing: 0.08em;
  color: var(--color-text-muted);
  padding: 0.75rem 0.65rem;
  border-bottom: 1px solid var(--color-border);
}

.data-table td {
  padding: 0.85rem 0.65rem;
  border-bottom: 1px solid var(--color-border-subtle);
  font-size: 0.88rem;
  vertical-align: middle;
}

.cell-primary {
  color: var(--color-text-title);
  font-weight: 600;
}

.cell-secondary {
  color: var(--color-text-muted);
  font-size: 0.78rem;
}

.mono {
  font-family: var(--font-mono);
}

.link-toggle {
  background: transparent;
  border: none;
  color: var(--color-accent);
  font-size: 0.85rem;
  font-weight: 600;
  text-decoration: underline;
  text-underline-offset: 3px;
}

.link-toggle:disabled {
  color: var(--color-text-muted);
  text-decoration: none;
  cursor: default;
}

.expand-row td {
  background: var(--color-bg-surface-soft);
}

.sub-sites {
  display: flex;
  flex-direction: column;
  gap: 0.55rem;
}

.sub-site-chip {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  padding: 0.55rem 0.8rem;
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  border-radius: 6px;
}

.block-form {
  display: grid;
  grid-template-columns: 1fr 1fr auto;
  gap: 0.75rem;
}

.blocked-list {
  display: flex;
  flex-direction: column;
  gap: 0.65rem;
  margin-top: 0.75rem;
}

.blocked-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  padding: 0.75rem 0.9rem;
  background: rgba(224, 90, 90, 0.06);
  border: 1px solid rgba(224, 90, 90, 0.22);
  border-radius: 6px;
}

.btn-sm {
  padding: 0.38rem 0.75rem;
  font-size: 0.78rem;
}

.alert-error {
  padding: 0.85rem 1rem;
  margin-bottom: 1.25rem;
  border-radius: 6px;
  background: rgba(224, 90, 90, 0.12);
  border: 1px solid rgba(224, 90, 90, 0.3);
  color: #f4a3a3;
}

.alert-success {
  padding: 0.85rem 1rem;
  margin-bottom: 1.25rem;
  border-radius: 6px;
  background: rgba(46, 168, 126, 0.12);
  border: 1px solid rgba(46, 168, 126, 0.3);
  color: #7ee3be;
}

.empty-note {
  color: var(--color-text-muted);
  font-size: 0.875rem;
  padding: 0.75rem 0;
}

@media (max-width: 760px) {
  .block-form {
    grid-template-columns: 1fr;
  }
}
</style>
