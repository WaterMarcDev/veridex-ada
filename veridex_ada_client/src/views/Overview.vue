<template>
  <div class="overview">
    <div class="container">
      <section class="hero-section">
        <div class="eyebrow">ENTERPRISE ACCESSIBILITY</div>
        <h1 class="hero-title">
          <span class="title-white">Trusted Intelligence.</span>
          <span class="title-orange">Accessibility Transformed.</span>
        </h1>
        <p class="hero-subtitle">
          Modern technology for the future of digital accessibility. VeriDex ADA combines automated browser telemetry and WCAG heuristics to help teams modernize compliance, mitigate legal risk, and achieve accessible digital outcomes.
        </p>

        <div class="hero-actions">
          <router-link to="/audit" class="btn btn-primary btn-lg">Start New Audit</router-link>
          <router-link to="/install" class="btn btn-secondary btn-lg">Install Widget</router-link>
          <router-link to="/methodology" class="btn btn-outline btn-lg">How It Works &rarr;</router-link>
        </div>
      </section>

      <div class="stats-grid">
        <div class="stat-card">
          <div class="stat-value">{{ stats.totalScans }}</div>
          <div class="stat-label">Total Audits Performed</div>
        </div>
        <div class="stat-card">
          <div class="stat-value">{{ stats.avgScore }}</div>
          <div class="stat-label">Average Compliance Score</div>
        </div>
        <div class="stat-card">
          <div class="stat-value">{{ stats.recentScans }}</div>
          <div class="stat-label">Scans in Last 24 Hours</div>
        </div>
      </div>

      <section class="features">
        <div class="section-badge">PLATFORM CAPABILITIES</div>
        <h2 class="features-title">Engineered for Enterprise Compliance</h2>
        
        <div class="features-grid">
          <div class="feature-card">
            <div class="feature-icon-wrap">
              <svg class="feature-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <circle cx="12" cy="12" r="9" />
                <path d="M12 3v4M12 17v4M3 12h4M17 12h4" />
                <circle cx="12" cy="12" r="3" />
              </svg>
            </div>
            <h3 class="feature-title">Real Browser Telemetry</h3>
            <p class="feature-text">Playwright headless Chromium automation with live axe-core accessibility engine evaluation.</p>
          </div>
          <div class="feature-card">
            <div class="feature-icon-wrap">
              <svg class="feature-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z" />
                <path d="M9 12l2 2 4-4" />
              </svg>
            </div>
            <h3 class="feature-title">Security & SSRF Defense</h3>
            <p class="feature-text">Strict URL validation, cloud metadata blocking, and private IPv4/IPv6 loopback filtration.</p>
          </div>
          <div class="feature-card">
            <div class="feature-icon-wrap">
              <svg class="feature-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <path d="M18 20V10M12 20V4M6 20v-6" />
                <circle cx="12" cy="4" r="1.5" />
              </svg>
            </div>
            <h3 class="feature-title">Impact-Weighted Scoring</h3>
            <p class="feature-text">WCAG 2.1 Level A & AA reports with severity deductions, affected DOM selectors, and remediation links.</p>
          </div>
          <div class="feature-card">
            <div class="feature-icon-wrap">
              <svg class="feature-icon-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <circle cx="12" cy="4" r="2" />
                <path d="M4 8h16M12 8v6M8 20l4-6 4 6" />
              </svg>
            </div>
            <h3 class="feature-title">Instant Accessibility Widget</h3>
            <p class="feature-text">Zero-dependency Shadow DOM embed providing end-users with 18+ real-time accommodations, voice screen reader, and 5 one-click accessibility profiles.</p>
          </div>
        </div>
      </section>

      <!-- Methodology Callout Banner -->
      <section class="methodology-banner">
        <div class="banner-inner">
          <div class="banner-text-wrap">
            <div class="section-badge">TRANSPARENT METHODOLOGY</div>
            <h2 class="banner-title">Understand How We Determine Your ADA Score</h2>
            <p class="banner-desc">
              Explore our full auditing lifecycle, the 5 core WCAG 2.1 compliance criteria, our severity deduction formulas, and the high-performance .NET 10 + Chromium architecture powering our platform.
            </p>
          </div>
          <router-link to="/methodology" class="btn btn-primary btn-lg banner-btn">
            Explore Approach &amp; Methodology &rarr;
          </router-link>
        </div>
      </section>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue';
import { getAllScans } from '../services/api';

const stats = ref({
  totalScans: 0,
  avgScore: 0,
  recentScans: 0
});

onMounted(async () => {
  try {
    const scans = await getAllScans(100);
    stats.value.totalScans = scans.length;
    stats.value.recentScans = scans.filter(s => {
      const created = new Date(s.createdAt);
      const dayAgo = new Date(Date.now() - 24 * 60 * 60 * 1000);
      return created > dayAgo;
    }).length;
    
    const completedScans = scans.filter(s => s.status === 'completed' && s.result);
    if (completedScans.length > 0) {
      const totalScore = completedScans.reduce((sum, s) => sum + (s.result?.score || 0), 0);
      stats.value.avgScore = Math.round(totalScore / completedScans.length);
    }
  } catch (error) {
    console.error('Failed to load stats:', error);
  }
});
</script>

<style scoped>
.overview {
  padding: 3rem 1.5rem 5rem;
}

.container {
  max-width: 1180px;
  margin: 0 auto;
}

.hero-section {
  text-align: left;
  max-width: 840px;
  margin-bottom: 4rem;
  padding-top: 1rem;
}

.eyebrow {
  display: inline-block;
  font-size: 0.8125rem;
  font-weight: 700;
  letter-spacing: 0.14em;
  color: var(--color-primary);
  margin-bottom: 1.25rem;
  text-transform: uppercase;
}

.hero-title {
  font-size: clamp(2.5rem, 5vw, 4rem);
  font-weight: 800;
  line-height: 1.1;
  letter-spacing: -0.03em;
  margin-bottom: 1.5rem;
  display: flex;
  flex-direction: column;
}

.title-white {
  color: var(--color-text-white);
}

.title-orange {
  color: var(--color-primary);
  background: var(--color-hero-gradient);
  -webkit-background-clip: text;
  -webkit-text-fill-color: transparent;
}

.hero-subtitle {
  font-size: 1.125rem;
  line-height: 1.7;
  color: var(--color-text-body);
  max-width: 720px;
  margin-bottom: 2.25rem;
}

.hero-actions {
  display: flex;
  gap: 1rem;
  align-items: center;
  flex-wrap: wrap;
}

.btn-lg {
  padding: 0.8125rem 1.75rem;
  font-size: 0.9375rem;
  border-radius: 6px;
}

.btn-outline {
  background: transparent;
  color: var(--color-text-title);
  border: 1px solid var(--color-border);
}

.btn-outline:hover {
  background: var(--color-bg-surface-hover);
  border-color: var(--color-border-strong);
  color: var(--color-text-white);
}

.stats-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 220px), 1fr));
  gap: 1.5rem;
  margin-bottom: 4.5rem;
}

.stat-card {
  background: var(--color-bg-card);
  border-radius: 0.75rem;
  border: 1px solid var(--color-border-subtle);
  padding: 2rem 1.5rem;
  text-align: left;
  transition: transform 0.2s ease, border-color 0.2s ease;
}

.stat-card:hover {
  border-color: rgba(255, 106, 0, 0.3);
  transform: translateY(-2px);
}

.stat-value {
  font-size: 3rem;
  font-weight: 800;
  line-height: 1;
  color: var(--color-primary);
  margin-bottom: 0.75rem;
  letter-spacing: -0.02em;
}

.stat-label {
  font-size: 0.9375rem;
  color: var(--color-text-body);
  font-weight: 500;
}

.features {
  margin-top: 4rem;
  text-align: center;
}

.section-badge {
  display: inline-block;
  font-size: 0.75rem;
  font-weight: 700;
  letter-spacing: 0.12em;
  color: var(--color-accent);
  margin-bottom: 0.75rem;
  text-transform: uppercase;
}

.features-title {
  font-size: 2.25rem;
  font-weight: 800;
  color: var(--color-text-white);
  letter-spacing: -0.02em;
  margin-bottom: 2.5rem;
}

.features-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 240px), 1fr));
  gap: 1.5rem;
}

.feature-card {
  background: var(--color-bg-card);
  border-radius: 0.75rem;
  border: 1px solid var(--color-border-subtle);
  padding: 2rem 1.5rem;
  text-align: left;
  transition: all 0.2s ease;
}

.feature-card:hover {
  border-color: rgba(255, 106, 0, 0.35);
  background: var(--color-bg-card-hover);
  transform: translateY(-3px);
}

.feature-icon-wrap {
  width: 48px;
  height: 48px;
  border-radius: 10px;
  background: rgba(255, 106, 0, 0.12);
  border: 1px solid rgba(255, 106, 0, 0.25);
  display: flex;
  align-items: center;
  justify-content: center;
  margin-bottom: 1.25rem;
  color: var(--color-primary);
  transition: all 0.2s ease;
}

.feature-card:hover .feature-icon-wrap {
  background: rgba(255, 106, 0, 0.22);
  border-color: var(--color-primary);
  color: #ffa114;
  box-shadow: 0 4px 16px rgba(255, 106, 0, 0.35);
  transform: translateY(-2px);
}

.feature-icon-svg {
  width: 24px;
  height: 24px;
}

.feature-title {
  font-size: 1.15rem;
  font-weight: 700;
  color: var(--color-text-white);
  margin-bottom: 0.5rem;
}

.feature-text {
  color: var(--color-text-body);
  font-size: 0.875rem;
  line-height: 1.6;
}

/* Methodology Banner */
.methodology-banner {
  margin-top: 4rem;
  background: var(--color-hero-bg);
  border: 1px solid rgba(198, 78, 39, 0.25);
  border-radius: 12px;
  padding: 2.5rem;
}

.banner-inner {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 2rem;
}

.banner-text-wrap {
  max-width: 700px;
  text-align: left;
}

.banner-title {
  font-size: 1.5rem;
  font-weight: 800;
  color: var(--color-text-title);
  margin-bottom: 0.6rem;
  letter-spacing: -0.02em;
}

.banner-desc {
  font-size: 0.9375rem;
  color: var(--color-text-body);
  line-height: 1.6;
}

.banner-btn {
  white-space: nowrap;
  flex-shrink: 0;
}

@media (max-width: 768px) {
  .overview {
    padding: 2rem 1rem 4rem;
  }

  .stat-card, .feature-card, .methodology-banner {
    padding: 1.5rem 1rem;
  }

  .stats-grid {
    margin-bottom: 2.5rem;
  }

  .hero-actions {
    flex-direction: column;
    align-items: stretch;
  }

  .banner-inner {
    flex-direction: column;
    align-items: flex-start;
  }

  .banner-btn {
    width: 100%;
  }
}
</style>
