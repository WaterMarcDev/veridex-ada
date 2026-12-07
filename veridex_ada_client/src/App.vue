<template>
  <div class="app">
    <nav class="nav">
      <div class="nav-container">
        <router-link to="/" class="nav-brand" aria-label="VeriDex ADA Home">
          <div class="brand-logo-wrap">
            <img :src="brandLogoSrc" alt="VeriDex" class="brand-logo-img" />
            <span class="brand-badge">ADA</span>
          </div>
        </router-link>

        <div class="nav-links" v-if="auth.isAuthenticated.value">
          <router-link to="/" class="nav-link">Overview</router-link>
          <router-link to="/audit" class="nav-link">New Audit</router-link>
          <router-link to="/methodology" class="nav-link">Methodology</router-link>
          <router-link to="/history" class="nav-link">History</router-link>
          <router-link to="/install" class="nav-link">Install Widget</router-link>
          <router-link v-if="auth.isAdmin.value" to="/admin" class="nav-link nav-admin">Admin</router-link>

          <button
            type="button"
            class="btn-theme-toggle"
            @click="toggleTheme"
            :aria-label="isDark ? 'Switch to light theme' : 'Switch to dark theme'"
            :title="isDark ? 'Switch to light theme' : 'Switch to dark theme'"
          >
            <svg v-if="isDark" class="theme-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <circle cx="12" cy="12" r="4"></circle>
              <path d="M12 2v2m0 16v2M4.93 4.93l1.41 1.41m11.32 11.32l1.41 1.41M2 12h2m16 0h2M6.34 17.66l-1.41 1.41M19.07 4.93l-1.41 1.41"></path>
            </svg>
            <svg v-else class="theme-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z"></path>
            </svg>
            <span class="theme-label">{{ isDark ? 'Light' : 'Dark' }}</span>
          </button>

          <div class="user-menu">
            <span class="user-name" :title="auth.user.value?.email">{{ auth.user.value?.name }}</span>
            <button type="button" class="btn-signout" @click="handleLogout">Sign Out</button>
          </div>
        </div>

        <div class="nav-links" v-else>
          <router-link to="/methodology" class="nav-link">Methodology</router-link>
          <button
            type="button"
            class="btn-theme-toggle"
            @click="toggleTheme"
            :aria-label="isDark ? 'Switch to light theme' : 'Switch to dark theme'"
            :title="isDark ? 'Switch to light theme' : 'Switch to dark theme'"
          >
            <svg v-if="isDark" class="theme-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <circle cx="12" cy="12" r="4"></circle>
              <path d="M12 2v2m0 16v2M4.93 4.93l1.41 1.41m11.32 11.32l1.41 1.41M2 12h2m16 0h2M6.34 17.66l-1.41 1.41M19.07 4.93l-1.41 1.41"></path>
            </svg>
            <svg v-else class="theme-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z"></path>
            </svg>
            <span class="theme-label">{{ isDark ? 'Light' : 'Dark' }}</span>
          </button>
          <router-link to="/login" class="btn btn-primary nav-cta">Sign In</router-link>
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
            <img :src="brandLogoSrc" alt="VeriDex" class="footer-logo-img" />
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
            <div class="footer-heading">Standards &amp; Architecture</div>
            <router-link to="/methodology" class="footer-link">Approach &amp; Methodology</router-link>
            <router-link to="/methodology#criteria" class="footer-link">5 Core Criteria</router-link>
            <router-link to="/methodology#scoring" class="footer-link">Scoring Algorithm</router-link>
            <router-link to="/methodology#tech-stack" class="footer-link">Tech Stack &amp; Tools</router-link>
          </div>
        </div>
      </div>

      <div class="footer-bottom">
        <p>&copy; 2026 VeriDex Solutions. All rights reserved.</p>
      </div>
    </footer>
  </div>
</template>

<script setup lang="ts">
import { onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { useAuth } from './stores/auth';
import { useTheme } from './stores/theme';

const auth = useAuth();
const router = useRouter();
const { isDark, brandLogoSrc, toggleTheme } = useTheme();

async function handleLogout() {
  await auth.logout();
  await router.push('/login');
}

onMounted(() => {
  if (auth.isAuthenticated.value) {
    void auth.fetchCurrentUser();
  }
});
</script>

<style scoped>
.app {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  background-color: var(--color-bg-dark);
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
  min-height: 70px;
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
  height: 36px;
  width: auto;
  object-fit: contain;
  display: block;
}

.brand-badge {
  font-size: 0.65rem;
  font-weight: 700;
  letter-spacing: 0.12em;
  background: rgba(212, 163, 89, 0.12);
  color: var(--color-accent);
  border: 1px solid rgba(212, 163, 89, 0.3);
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
  color: var(--color-text-body);
  font-weight: 500;
  font-size: 0.9rem;
  padding: 0.45rem 0;
  border-bottom: 1.5px solid transparent;
  transition: color 0.2s ease, border-color 0.2s ease;
}

.nav-link:hover {
  color: var(--color-text-white);
}

.nav-link.router-link-active {
  color: var(--color-text-white);
  border-bottom-color: var(--color-accent);
}

.nav-admin {
  color: var(--color-accent);
}

.user-menu {
  display: flex;
  align-items: center;
  gap: 0.65rem;
  margin-left: 0.5rem;
  padding-left: 0.85rem;
  border-left: 1px solid var(--color-border);
}

.user-name {
  font-size: 0.82rem;
  font-weight: 600;
  color: var(--color-text-title);
  max-width: 150px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.btn-theme-toggle {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  background: var(--color-bg-surface-soft);
  border: 1px solid var(--color-border);
  color: var(--color-text-title);
  font-size: 0.78rem;
  font-weight: 600;
  padding: 0.36rem 0.72rem;
  border-radius: 9999px;
  transition: background-color 0.2s ease, border-color 0.2s ease, color 0.2s ease;
}

.btn-theme-toggle:hover {
  background: var(--color-bg-surface-hover);
  border-color: var(--color-border-strong);
  color: var(--color-text-white);
}

.theme-icon {
  width: 15px;
  height: 15px;
  color: var(--color-accent);
  flex-shrink: 0;
}

.theme-label {
  line-height: 1;
}

.btn-signout {
  background: transparent;
  border: 1px solid var(--color-border);
  color: var(--color-text-body);
  font-size: 0.78rem;
  font-weight: 600;
  padding: 0.35rem 0.7rem;
  border-radius: 5px;
  transition: all 0.2s ease;
}

.btn-signout:hover {
  color: var(--color-text-white);
  border-color: var(--color-border-strong);
}

.nav-cta {
  padding: 0.5rem 1.125rem;
  font-size: 0.875rem;
  border-radius: 6px;
}

.main {
  flex: 1;
}

/* Footer */
.app-footer {
  background: var(--color-bg-footer);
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
  height: 30px;
  width: auto;
  object-fit: contain;
}

.footer-tagline {
  font-size: 0.875rem;
  color: var(--color-text-muted);
  line-height: 1.55;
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
  font-size: 0.72rem;
  font-weight: 700;
  letter-spacing: 0.12em;
  text-transform: uppercase;
  color: var(--color-text-title);
  margin-bottom: 0.4rem;
}

.footer-link {
  font-size: 0.875rem;
  color: var(--color-text-muted);
  text-decoration: none;
  transition: color 0.2s ease;
}

.footer-link:hover {
  color: var(--color-accent);
}

.footer-bottom {
  max-width: 1240px;
  margin: 0 auto;
  padding-top: 1.5rem;
  border-top: 1px solid var(--color-border-subtle);
  text-align: center;
  font-size: 0.8125rem;
  color: var(--color-text-muted);
}

@media (max-width: 960px) {
  .nav-container {
    height: auto;
    padding: 0.85rem 0;
    flex-direction: column;
    gap: 0.85rem;
  }

  .nav-links {
    flex-wrap: wrap;
    justify-content: center;
    gap: 0.75rem;
  }

  .user-menu {
    margin-left: 0;
    padding-left: 0;
    border-left: none;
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
