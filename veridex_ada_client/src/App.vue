<template>
  <div class="app">
    <nav class="nav">
      <div class="nav-container">
        <router-link to="/" class="nav-brand">
          <div class="brand-logo-wrap">
            <svg class="brand-icon" viewBox="0 0 36 32" fill="none" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">
              <path d="M4 6L18 20L32 6" stroke="url(#vd-grad-1)" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"/>
              <path d="M10 16L18 24L26 16" stroke="url(#vd-grad-2)" stroke-width="4" stroke-linecap="round" stroke-linejoin="round"/>
              <defs>
                <linearGradient id="vd-grad-1" x1="4" y1="6" x2="32" y2="20" gradientUnits="userSpaceOnUse">
                  <stop stop-color="#FFA114"/>
                  <stop offset="1" stop-color="#FF5500"/>
                </linearGradient>
                <linearGradient id="vd-grad-2" x1="10" y1="16" x2="26" y2="24" gradientUnits="userSpaceOnUse">
                  <stop stop-color="#FFB547"/>
                  <stop offset="1" stop-color="#FF6A00"/>
                </linearGradient>
              </defs>
            </svg>
            <div class="brand-text-col">
              <div class="brand-title">
                <span class="brand-veri">Veri</span><span class="brand-dex">Dex</span>
                <span class="brand-badge">ADA</span>
              </div>
              <span class="brand-tagline">— TRUSTED INTELLIGENCE, ACCESSIBILITY TRANSFORMED —</span>
            </div>
          </div>
        </router-link>

        <div class="nav-links">
          <router-link to="/" class="nav-link">Overview</router-link>
          <router-link to="/audit" class="nav-link">New Audit</router-link>
          <router-link to="/history" class="nav-link">History</router-link>
          <router-link to="/install" class="nav-link">Install Widget</router-link>
          <router-link to="/audit" class="btn btn-primary nav-cta">Start Audit</router-link>
        </div>
      </div>
    </nav>

    <main class="main">
      <router-view />
    </main>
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
  height: 72px;
}

.nav-brand {
  text-decoration: none;
  display: flex;
  align-items: center;
}

.brand-logo-wrap {
  display: flex;
  align-items: center;
  gap: 0.875rem;
}

.brand-icon {
  width: 38px;
  height: 34px;
  flex-shrink: 0;
}

.brand-text-col {
  display: flex;
  flex-direction: column;
}

.brand-title {
  font-size: 1.45rem;
  font-weight: 800;
  letter-spacing: -0.02em;
  display: flex;
  align-items: center;
  gap: 0.35rem;
  line-height: 1.1;
}

.brand-veri {
  color: #ffffff;
}

.brand-dex {
  color: var(--color-primary);
}

.brand-badge {
  font-size: 0.65rem;
  font-weight: 700;
  letter-spacing: 0.05em;
  background: rgba(255, 106, 0, 0.15);
  color: var(--color-accent);
  border: 1px solid rgba(255, 106, 0, 0.3);
  padding: 0.125rem 0.375rem;
  border-radius: 4px;
  margin-left: 0.25rem;
}

.brand-tagline {
  font-size: 0.55rem;
  font-weight: 700;
  color: #94a3b8;
  letter-spacing: 0.12em;
  margin-top: 0.15rem;
}

.nav-links {
  display: flex;
  align-items: center;
  gap: 1.75rem;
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

@media (max-width: 768px) {
  .nav-container {
    height: auto;
    padding: 1rem 0;
    flex-direction: column;
    gap: 1rem;
  }
  
  .nav-links {
    flex-wrap: wrap;
    justify-content: center;
    gap: 1rem;
  }
}
</style>
