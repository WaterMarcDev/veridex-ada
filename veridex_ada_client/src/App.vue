<template>
  <div class="app">
    <nav class="nav">
      <div class="nav-container">
        <router-link to="/" class="nav-brand" aria-label="VeriDex ADA Home">
          <div class="brand-logo-wrap">
            <img src="/veridex-logo.png" alt="VeriDex" class="brand-logo-img" />
            <span class="brand-badge">ADA</span>
          </div>
        </router-link>

        <div class="nav-links">
          <router-link to="/" class="nav-link">Overview</router-link>
          <router-link to="/audit" class="nav-link">New Audit</router-link>
          <router-link to="/methodology" class="nav-link">Methodology</router-link>
          <router-link to="/history" class="nav-link">History</router-link>
          <router-link to="/install" class="nav-link">Install Widget</router-link>
          <router-link to="/audit" class="btn btn-primary nav-cta">Start Audit</router-link>
        </div>
      </div>
    </nav>

    <main class="main">
      <router-view />
    </main>

    <footer class="app-footer">
      <div class="footer-container">
        <div class="footer-brand">
          <div class="brand-logo-wrap">
            <img src="/veridex-logo.png" alt="VeriDex" class="footer-logo-img" />
            <span class="brand-badge">ADA</span>
          </div>
          <p class="footer-tagline">
            Automated browser telemetry, WCAG 2.1 Level A/AA heuristics, and client-side remediation.
          </p>
        </div>

        <div class="footer-links-group">
          <div class="footer-col">
            <div class="footer-heading">Platform</div>
            <router-link to="/" class="footer-link">Overview</router-link>
            <router-link to="/audit" class="footer-link">New Audit</router-link>
            <router-link to="/history" class="footer-link">Audit History</router-link>
            <router-link to="/install" class="footer-link">Install Widget</router-link>
          </div>
          <div class="footer-col">
            <div class="footer-heading">Standards & Architecture</div>
            <router-link to="/methodology" class="footer-link">Approach & Methodology</router-link>
            <router-link to="/methodology#criteria" class="footer-link">5 Core Criteria</router-link>
            <router-link to="/methodology#scoring" class="footer-link">Scoring Algorithm</router-link>
            <router-link to="/methodology#tech-stack" class="footer-link">Tech Stack & Tools</router-link>
          </div>
        </div>
      </div>

      <div class="footer-bottom">
        <p>&copy; 2026 VeriDex Solutions. All rights reserved. Built with ASP.NET Core &amp; Chromium Playwright.</p>
      </div>
    </footer>
  </div>
</template>

<script setup lang="ts">
// Main app component with VeriDex brand theme
</script>

<style scoped>
.app {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  background-color: var(--color-bg-dark);
  background-image: 
    radial-gradient(circle at 85% 20%, rgba(255, 106, 0, 0.08) 0%, transparent 45%),
    radial-gradient(rgba(255, 106, 0, 0.07) 1px, transparent 1px);
  background-size: 100% 100%, 28px 28px;
  background-attachment: fixed;
  color: var(--color-text-body);
}

.nav {
  background: var(--color-bg-nav);
  border-bottom: 1px solid var(--color-border-subtle);
  padding: 0 1.5rem;
  position: sticky;
  top: 0;
  z-index: 100;
  backdrop-filter: blur(12px);
}

.nav-container {
  max-width: 1240px;
  margin: 0 auto;
  display: flex;
  align-items: center;
  justify-content: space-between;
  min-height: 72px;
  height: auto;
  padding: 0.5rem 0;
}

.nav-brand {
  text-decoration: none;
  display: flex;
  align-items: center;
}

.brand-logo-wrap {
  display: flex;
  align-items: center;
  gap: 0.65rem;
}

.brand-logo-img {
  height: 38px;
  width: auto;
  object-fit: contain;
  display: block;
}

.brand-badge {
  font-size: 0.65rem;
  font-weight: 800;
  letter-spacing: 0.08em;
  background: rgba(255, 106, 0, 0.15);
  color: var(--color-accent);
  border: 1px solid rgba(255, 106, 0, 0.35);
  padding: 0.15rem 0.45rem;
  border-radius: 4px;
}

.nav-links {
  display: flex;
  align-items: center;
  gap: 1.15rem;
  flex-wrap: wrap;
}

.nav-link {
  text-decoration: none;
  color: #cbd5e1;
  font-weight: 500;
  font-size: 0.9375rem;
  padding: 0.5rem 0;
  border-bottom: 2px solid transparent;
  transition: all 0.2s ease;
}

.nav-link:hover {
  color: #ffffff;
}

.nav-link.router-link-active {
  color: var(--color-primary);
  border-bottom-color: var(--color-primary);
}

.nav-cta {
  padding: 0.5rem 1.125rem;
  font-size: 0.875rem;
  border-radius: 6px;
  margin-left: 0.5rem;
}

.main {
  flex: 1;
}

/* Footer */
.app-footer {
  background: #060a14;
  border-top: 1px solid var(--color-border);
  padding: 3rem 1.5rem 2rem;
  margin-top: auto;
}

.footer-container {
  max-width: 1240px;
  margin: 0 auto;
  display: flex;
  justify-content: space-between;
  gap: 3rem;
  margin-bottom: 2.5rem;
}

.footer-brand {
  max-width: 380px;
}

.footer-logo-img {
  height: 32px;
  width: auto;
  object-fit: contain;
}

.footer-tagline {
  font-size: 0.875rem;
  color: var(--color-text-muted);
  line-height: 1.5;
  margin-top: 0.75rem;
}

.footer-links-group {
  display: flex;
  gap: 3.5rem;
}

.footer-col {
  display: flex;
  flex-direction: column;
  gap: 0.6rem;
}

.footer-heading {
  font-size: 0.75rem;
  font-weight: 800;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--color-text-title);
  margin-bottom: 0.4rem;
}

.footer-link {
  font-size: 0.875rem;
  color: #94a3b8;
  text-decoration: none;
  transition: color 0.2s ease;
}

.footer-link:hover {
  color: var(--color-primary);
}

.footer-bottom {
  max-width: 1240px;
  margin: 0 auto;
  padding-top: 1.5rem;
  border-top: 1px solid rgba(255, 255, 255, 0.05);
  text-align: center;
  font-size: 0.8125rem;
  color: var(--color-text-muted);
}

@media (max-width: 920px) {
  .nav-container {
    height: auto;
    padding: 1rem 0;
    flex-direction: column;
    gap: 1rem;
  }
  
  .nav-links {
    flex-wrap: wrap;
    justify-content: center;
    gap: 0.85rem;
  }

  .nav-cta {
    margin-left: 0;
  }

  .footer-container {
    flex-direction: column;
    gap: 2rem;
  }

  .footer-links-group {
    flex-direction: column;
    gap: 1.5rem;
  }
}
</style>
